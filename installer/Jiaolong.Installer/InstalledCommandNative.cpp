#include "InstalledCommandNative.h"
#include <windows.h>
#include <shellapi.h>
#include <msi.h>
#include <msiquery.h>
#include <vector>

bool IsExpectedServiceConfiguration(DWORD type, const wchar_t* account)
{
    return type == SERVICE_WIN32_OWN_PROCESS && account && _wcsicmp(account, L"LocalSystem") == 0;
}


static bool HasUpgradeJournalCaptureProtocol(MSIHANDLE database)
{
    MSIHANDLE caView = 0, caRecord = 0, propView = 0, propRecord = 0;
    bool hasAction = false, hasSecureProp = false;
    if (MsiDatabaseOpenViewW(database,
            L"SELECT `Source`, `Target` FROM `CustomAction` WHERE `Action` = 'CaptureUpgradeJournal'", &caView) == ERROR_SUCCESS &&
        MsiViewExecute(caView, 0) == ERROR_SUCCESS && MsiViewFetch(caView, &caRecord) == ERROR_SUCCESS) {
        wchar_t source[256]{}, target[256]{};
        DWORD sLen = static_cast<DWORD>(std::size(source)), tLen = static_cast<DWORD>(std::size(target));
        if (MsiRecordGetStringW(caRecord, 1, source, &sLen) == ERROR_SUCCESS &&
            MsiRecordGetStringW(caRecord, 2, target, &tLen) == ERROR_SUCCESS) {
            hasAction = std::wstring(source) == L"UpgradeJournalCA" && std::wstring(target) == L"CaptureUpgradeJournal";
        }
    }
    if (MsiDatabaseOpenViewW(database,
            L"SELECT `Value` FROM `Property` WHERE `Property` = 'SecureCustomProperties'", &propView) == ERROR_SUCCESS &&
        MsiViewExecute(propView, 0) == ERROR_SUCCESS && MsiViewFetch(propView, &propRecord) == ERROR_SUCCESS) {
        wchar_t props[4096]{};
        DWORD pLen = static_cast<DWORD>(std::size(props));
        if (MsiRecordGetStringW(propRecord, 1, props, &pLen) == ERROR_SUCCESS) {
            std::wstring text = L";" + std::wstring(props) + L";";
            hasSecureProp = text.find(L";XISURA_SERVICE_ARGUMENTS;") != std::wstring::npos;
        }
    }
    if (propRecord) MsiCloseHandle(propRecord);
    if (propView) MsiCloseHandle(propView);
    if (caRecord) MsiCloseHandle(caRecord);
    if (caView) MsiCloseHandle(caView);
    return hasAction && hasSecureProp;
}

bool CachedServiceArgumentsMatch(const std::wstring& product, const std::wstring& root)
{
    wchar_t package[32768]{};
    DWORD length = static_cast<DWORD>(std::size(package));
    if (MsiGetProductInfoW(product.c_str(), L"LocalPackage", package, &length) != ERROR_SUCCESS || length == 0) return false;
    MSIHANDLE database = 0, view = 0, record = 0, extra = 0;
    bool matches = false;
    if (MsiOpenDatabaseW(package, nullptr, &database) == ERROR_SUCCESS &&
        MsiDatabaseOpenViewW(database, L"SELECT `Arguments` FROM `ServiceInstall` WHERE `Name` = 'JiaolongControlService'", &view) == ERROR_SUCCESS &&
        MsiViewExecute(view, 0) == ERROR_SUCCESS && MsiViewFetch(view, &record) == ERROR_SUCCESS) {
        wchar_t arguments[32768]{};
        DWORD size = static_cast<DWORD>(std::size(arguments));
        if (MsiRecordGetStringW(record, 1, arguments, &size) == ERROR_SUCCESS &&
            MsiViewFetch(view, &extra) == ERROR_NO_MORE_ITEMS) {
            std::wstring expected = root.empty() ? L"" : L"--control-journal-root \"" + root + L"\"";
            matches = expected == arguments ||
                (std::wstring(arguments) == L"[XISURA_SERVICE_ARGUMENTS]" && HasUpgradeJournalCaptureProtocol(database));
        }
    }
    if (extra) MsiCloseHandle(extra);
    if (record) MsiCloseHandle(record);
    if (view) MsiCloseHandle(view);
    if (database) MsiCloseHandle(database);
    return matches;
}

bool CaptureInstalledJournalRoot(const std::wstring& product, std::wstring& journalRoot)
{
    journalRoot.clear();
    bool related = false;
    for (DWORD index = 0;; ++index) {
        wchar_t candidate[39]{};
        UINT result = MsiEnumRelatedProductsW(L"{6D5E0FE5-7C27-4BB5-AE48-CA1A5E7E9B39}", 0, index, candidate);
        if (result == ERROR_NO_MORE_ITEMS) break;
        if (result != ERROR_SUCCESS) return false;
        if (_wcsicmp(candidate, product.c_str()) == 0) { related = true; break; }
    }
    if (!related) return false;
    wchar_t executable[32768]{};
    DWORD size = static_cast<DWORD>(std::size(executable));
    if (MsiGetComponentPathW(product.c_str(), L"{8AF0AA5E-6AD4-4BC8-8F2F-B0B5F5D3F43F}", executable, &size) != INSTALLSTATE_LOCAL ||
        size == 0 || size >= std::size(executable)) return false;
    SC_HANDLE manager = OpenSCManagerW(nullptr, nullptr, SC_MANAGER_CONNECT);
    if (!manager) return false;
    SC_HANDLE service = OpenServiceW(manager, L"JiaolongControlService", SERVICE_QUERY_CONFIG);
    if (!service) { CloseServiceHandle(manager); return false; }
    DWORD needed = 0;
    QueryServiceConfigW(service, nullptr, 0, &needed);
    bool ok = false;
    if (GetLastError() == ERROR_INSUFFICIENT_BUFFER && needed > 0 && needed <= 8192) {
        std::vector<BYTE> buffer(needed);
        auto config = reinterpret_cast<QUERY_SERVICE_CONFIGW*>(buffer.data());
        if (QueryServiceConfigW(service, config, needed, &needed) && config->lpBinaryPathName &&
            IsExpectedServiceConfiguration(config->dwServiceType, config->lpServiceStartName) &&
            ParseInstalledCommand(config->lpBinaryPathName, executable, journalRoot))
            ok = journalRoot.empty() || IsPlainJournalDirectory(journalRoot);
    }
    CloseServiceHandle(service);
    CloseServiceHandle(manager);
    if (!ok) journalRoot.clear();
    return ok;
}

bool IsPlainJournalDirectory(const std::wstring& root)
{
    return IsPlainJournalDirectory(root, GetFileAttributesW);
}

bool IsPlainJournalDirectory(const std::wstring& root, DWORD (*attributes)(LPCWSTR))
{
    if (root.size() < 4 || (root[0] != L'C' && root[0] != L'c') || root[1] != L':' || root[2] != L'\\') return false;
    DWORD drive = attributes(root.substr(0, 3).c_str());
    if (drive == INVALID_FILE_ATTRIBUTES || !(drive & FILE_ATTRIBUTE_DIRECTORY) || (drive & FILE_ATTRIBUTE_REPARSE_POINT)) return false;
    for (size_t pos = 3;;) {
        auto end = root.find(L'\\', pos);
        auto segment = root.substr(pos, end == std::wstring::npos ? end : end - pos);
        if (segment.empty() || segment.back() == L'.' || segment.back() == L' ' || segment.find(L':') != std::wstring::npos) return false;
        auto path = root.substr(0, end);
        DWORD attrs = attributes(path.c_str());
        if (attrs == INVALID_FILE_ATTRIBUTES || !(attrs & FILE_ATTRIBUTE_DIRECTORY) || (attrs & FILE_ATTRIBUTE_REPARSE_POINT)) return false;
        if (end == std::wstring::npos) break;
        pos = end + 1;
    }
    DWORD attrs = attributes((root + L"\\control-execution.json").c_str());
    return attrs != INVALID_FILE_ATTRIBUTES && !(attrs & (FILE_ATTRIBUTE_DIRECTORY | FILE_ATTRIBUTE_REPARSE_POINT));
}

bool ParseInstalledCommand(const std::wstring& command, const std::wstring& expectedExecutable, std::wstring& journalRoot)
{
    journalRoot.clear();
    if (command.empty() || command.find_first_of(L"%\r\n") != std::wstring::npos) return false;
    int count = 0;
    LPWSTR* argv = CommandLineToArgvW(command.c_str(), &count);
    if (!argv) return false;
    bool valid = false;
    do {
        if ((count != 1 && count != 3) || _wcsicmp(argv[0], expectedExecutable.c_str()) != 0) break;
        std::wstring prefix = L"\"" + std::wstring(argv[0]) + L"\"";
        if (count == 1) { valid = command == prefix; break; }
        if (std::wstring(argv[1]) != L"--control-journal-root") break;
        std::wstring root = argv[2];
        if (root.size() <= 3 || (root[0] != L'C' && root[0] != L'c') || root[1] != L':' || root[2] != L'\\' ||
            root.back() == L'\\' || root.find_first_of(L"/%\"*?<>|\r\n", 3) != std::wstring::npos || root.find(L':', 2) != std::wstring::npos) break;
        bool pathValid = true;
        for (wchar_t c : root) if (c < 32) { pathValid = false; break; }
        for (size_t start = 3; start < root.size();) {
            auto end = root.find(L'\\', start);
            auto segment = root.substr(start, end == std::wstring::npos ? end : end - start);
            if (segment.empty() || segment.back() == L'.' || segment.back() == L' ') { pathValid = false; break; }
            if (end == std::wstring::npos) break;
            start = end + 1;
        }
        if (!pathValid) break;
        std::wstring base = prefix + L" --control-journal-root ";
        if (command != base + L"\"" + root + L"\"" && (root.find_first_of(L" \t") != std::wstring::npos || command != base + root)) break;
        journalRoot = root;
        valid = true;
    } while (false);
    LocalFree(argv);
    return valid;
}
