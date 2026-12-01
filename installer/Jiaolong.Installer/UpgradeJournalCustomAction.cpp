#include "UpgradeJournalCustomAction.h"
#include "InstalledCommandNative.h"
#include <msi.h>
#include <msiquery.h>
#include <vector>

ServiceRollbackDecision DecideServiceRollback(const std::wstring& originalImage,
    const std::wstring& currentImage, const std::wstring& verifiedExecutable)
{
    if (verifiedExecutable.empty() || verifiedExecutable.find(L'\0') != std::wstring::npos ||
        originalImage.find(L'\0') != std::wstring::npos || currentImage.find(L'\0') != std::wstring::npos)
        return ServiceRollbackDecision::Reject;
    std::wstring originalRoot, currentRoot;
    if (!ParseInstalledCommand(originalImage, verifiedExecutable, originalRoot) ||
        !ParseInstalledCommand(currentImage, verifiedExecutable, currentRoot))
        return ServiceRollbackDecision::Reject;
    if (currentImage == originalImage) return ServiceRollbackDecision::Unchanged;
    return currentRoot.empty() ? ServiceRollbackDecision::Restore : ServiceRollbackDecision::Reject;
}

bool ServiceIsAbsent(const std::wstring& serviceName)
{
    SC_HANDLE manager = OpenSCManagerW(nullptr, nullptr, SC_MANAGER_CONNECT);
    if (!manager) return false;
    SC_HANDLE service = OpenServiceW(manager, serviceName.c_str(), SERVICE_QUERY_CONFIG);
    DWORD error = service ? ERROR_SUCCESS : GetLastError();
    if (service) CloseServiceHandle(service);
    CloseServiceHandle(manager);
    return error == ERROR_SERVICE_DOES_NOT_EXIST;
}

bool BuildUpgradeJournalArguments(const std::wstring& product,
    bool (*capture)(const std::wstring&, std::wstring&), std::wstring& arguments)
{
    arguments.clear();
    if (product.empty()) return true;
    if (product.size() != 38 || product.front() != L'{' || product.back() != L'}' || product.find(L';') != std::wstring::npos) return false;
    std::wstring root;
    if (!capture(product, root)) return false;
    if (!root.empty()) arguments = L"--control-journal-root \"" + root + L"\"";
    return true;
}

static bool ReadProperty(MSIHANDLE session, LPCWSTR name, std::wstring& value)
{
    DWORD length = 0;
    wchar_t empty[1]{};
    UINT result = MsiGetPropertyW(session, name, empty, &length);
    if ((result != ERROR_SUCCESS && result != ERROR_MORE_DATA) || length > 38) return false;
    std::vector<wchar_t> buffer(static_cast<size_t>(length) + 1);
    DWORD capacity = static_cast<DWORD>(buffer.size());
    if (MsiGetPropertyW(session, name, buffer.data(), &capacity) != ERROR_SUCCESS) return false;
    value.assign(buffer.data());
    return true;
}

static bool ReadLargeProperty(MSIHANDLE session, LPCWSTR name, std::wstring& value)
{
    DWORD length = 0;
    wchar_t empty[1]{};
    UINT result = MsiGetPropertyW(session, name, empty, &length);
    if ((result != ERROR_SUCCESS && result != ERROR_MORE_DATA) || length > 65535) return false;
    std::vector<wchar_t> buffer(static_cast<size_t>(length) + 1);
    DWORD capacity = static_cast<DWORD>(buffer.size());
    if (MsiGetPropertyW(session, name, buffer.data(), &capacity) != ERROR_SUCCESS) return false;
    value.assign(buffer.data());
    return true;
}

extern "C" __declspec(dllexport) UINT __stdcall PrepareServiceRollback(MSIHANDLE session)
{
    std::wstring product, installed, root, disabled, rollbackDisabled;
    if (!ReadProperty(session, L"Installed", installed) || installed.empty() ||
        !ReadProperty(session, L"DISABLEROLLBACK", disabled) || !disabled.empty() ||
        !ReadProperty(session, L"RollbackDisabled", rollbackDisabled) || !rollbackDisabled.empty() ||
        !ReadProperty(session, L"ProductCode", product) || !CaptureInstalledJournalRoot(product, root)) return ERROR_INSTALL_FAILURE;
    wchar_t executable[32768]{};
    DWORD size = static_cast<DWORD>(std::size(executable));
    if (MsiGetComponentPathW(product.c_str(), L"{8AF0AA5E-6AD4-4BC8-8F2F-B0B5F5D3F43F}", executable, &size) != INSTALLSTATE_LOCAL ||
        size == 0 || size >= std::size(executable)) return ERROR_INSTALL_FAILURE;
    std::wstring confirm;
    if (!CaptureInstalledJournalRoot(product, confirm) || confirm != root) return ERROR_INSTALL_FAILURE;
    wchar_t finalExecutable[32768]{};
    DWORD finalSize = static_cast<DWORD>(std::size(finalExecutable));
    if (MsiGetComponentPathW(product.c_str(), L"{8AF0AA5E-6AD4-4BC8-8F2F-B0B5F5D3F43F}", finalExecutable, &finalSize) != INSTALLSTATE_LOCAL ||
        _wcsicmp(executable, finalExecutable) != 0) return ERROR_INSTALL_FAILURE;
    std::wstring image = L"\"" + std::wstring(executable) + L"\"";
    if (!root.empty()) image += L" --control-journal-root \"" + root + L"\"";
    if (MsiSetPropertyW(session, L"XISURA_ROLLBACK_IMAGE", image.c_str()) != ERROR_SUCCESS) return ERROR_INSTALL_FAILURE;
    std::wstring payload = std::wstring(executable) + L"\n" + image;
    return MsiSetPropertyW(session, L"RestoreServiceRollback", payload.c_str()) == ERROR_SUCCESS ? ERROR_SUCCESS : ERROR_INSTALL_FAILURE;
}

extern "C" __declspec(dllexport) UINT __stdcall RestoreServiceRollback(MSIHANDLE session)
{
    std::wstring payload;
    if (!ReadLargeProperty(session, L"CustomActionData", payload) || payload.empty()) return ERROR_INSTALL_FAILURE;
    auto split = payload.find(L'\n');
    if (split == std::wstring::npos || split == 0 || split + 1 >= payload.size()) return ERROR_INSTALL_FAILURE;
    std::wstring verifiedExecutable = payload.substr(0, split);
    std::wstring originalImage = payload.substr(split + 1);
    SC_HANDLE manager = OpenSCManagerW(nullptr, nullptr, SC_MANAGER_CONNECT);
    if (!manager) return ERROR_INSTALL_FAILURE;
    SC_HANDLE service = OpenServiceW(manager, L"JiaolongControlService", SERVICE_QUERY_CONFIG | SERVICE_QUERY_STATUS | SERVICE_CHANGE_CONFIG);
    if (!service) { CloseServiceHandle(manager); return ERROR_INSTALL_FAILURE; }
    UINT outcome = ERROR_INSTALL_FAILURE;
    SERVICE_STATUS_PROCESS status{};
    DWORD needed = 0;
    if (QueryServiceStatusEx(service, SC_STATUS_PROCESS_INFO, reinterpret_cast<LPBYTE>(&status), sizeof(status), &needed) &&
        status.dwCurrentState == SERVICE_STOPPED) {
        DWORD cfgNeeded = 0;
        QueryServiceConfigW(service, nullptr, 0, &cfgNeeded);
        if (GetLastError() == ERROR_INSUFFICIENT_BUFFER && cfgNeeded > 0 && cfgNeeded <= 8192) {
            std::vector<BYTE> buffer(cfgNeeded);
            auto config = reinterpret_cast<QUERY_SERVICE_CONFIGW*>(buffer.data());
            if (QueryServiceConfigW(service, config, cfgNeeded, &cfgNeeded) && config->lpBinaryPathName &&
                IsExpectedServiceConfiguration(config->dwServiceType, config->lpServiceStartName)) {
                auto decision = DecideServiceRollback(originalImage, config->lpBinaryPathName, verifiedExecutable);
                if (decision == ServiceRollbackDecision::Unchanged) {
                    outcome = ERROR_SUCCESS;
                } else if (decision == ServiceRollbackDecision::Restore &&
                    ChangeServiceConfigW(service, SERVICE_NO_CHANGE, SERVICE_NO_CHANGE, SERVICE_NO_CHANGE,
                        originalImage.c_str(), nullptr, nullptr, nullptr, nullptr, nullptr, nullptr)) {
                    outcome = ERROR_SUCCESS;
                }
            }
        }
    }
    CloseServiceHandle(service);
    CloseServiceHandle(manager);
    return outcome;
}

extern "C" __declspec(dllexport) UINT __stdcall CaptureUpgradeJournal(MSIHANDLE session)
{
    std::wstring product, installed, disabled, rollbackDisabled;
    if (!ReadProperty(session, L"WIX_UPGRADE_DETECTED", product) || !ReadProperty(session, L"Installed", installed) ||
        !ReadProperty(session, L"DISABLEROLLBACK", disabled) || !ReadProperty(session, L"RollbackDisabled", rollbackDisabled)) return ERROR_INSTALL_FAILURE;
    if (product.empty() && !installed.empty() && !ReadProperty(session, L"ProductCode", product)) return ERROR_INSTALL_FAILURE;
    if (!product.empty() && (!disabled.empty() || !rollbackDisabled.empty())) return ERROR_INSTALL_FAILURE;
    if (product.empty() && !ServiceIsAbsent(L"JiaolongControlService")) return ERROR_INSTALL_FAILURE;
    std::wstring arguments;
    if (!BuildUpgradeJournalArguments(product, CaptureInstalledJournalRoot, arguments)) return ERROR_INSTALL_FAILURE;
    if (!product.empty()) {
        std::wstring root;
        if (!CaptureInstalledJournalRoot(product, root) || !CachedServiceArgumentsMatch(product, root) ||
            arguments != (root.empty() ? L"" : L"--control-journal-root \"" + root + L"\"")) return ERROR_INSTALL_FAILURE;
    }
    return MsiSetPropertyW(session, L"XISURA_SERVICE_ARGUMENTS", arguments.c_str()) == ERROR_SUCCESS
        ? ERROR_SUCCESS : ERROR_INSTALL_FAILURE;
}
