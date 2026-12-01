#include <cassert>
#include <string>
#include <windows.h>
#include <msi.h>
#include <msiquery.h>
#include "../../installer/Jiaolong.Installer/InstalledCommandNative.h"
#include "../../installer/Jiaolong.Installer/UpgradeJournalCustomAction.h"

extern "C" UINT __stdcall CaptureUpgradeJournal(MSIHANDLE session);
extern "C" UINT __stdcall PrepareServiceRollback(MSIHANDLE session);

void TestRollbackDecision()
{
    const std::wstring exe = L"C:\\Program Files\\XISURA\\Jiaolong.Service.exe";
    const std::wstring bare = L"\"" + exe + L"\"";
    const std::wstring original = bare + L" --control-journal-root \"C:\\ProgramData\\XISURA\\journal\"";
    using Decision = ServiceRollbackDecision;
    assert(DecideServiceRollback(original, bare, exe) == Decision::Restore);
    assert(DecideServiceRollback(original, original, exe) == Decision::Unchanged);
    assert(DecideServiceRollback(bare, bare, exe) == Decision::Unchanged);
    for (const auto& current : std::initializer_list<std::wstring>{
        L"", exe, L"\"C:\\Other\\Jiaolong.Service.exe\"", bare + L" --other",
        bare + L" --control-journal-root \"C:\\different\"", bare + L" --control-journal-root C:\\different"
    }) assert(DecideServiceRollback(original, current, exe) == Decision::Reject);
    for (const auto& invalid : std::initializer_list<std::wstring>{
        L"", exe, L"\"C:\\Other\\Jiaolong.Service.exe\"", bare + L" --other",
        bare + L" --control-journal-root \"D:\\journal\"",
        bare + L" --control-journal-root \"C:\\a\\..\\journal\"",
        bare + L" --control-journal-root \"C:\\a:stream\"",
        bare + L" --control-journal-root \"%TEMP%\"",
        bare + L" --control-journal-root \"C:\\journal\" --extra",
        original + std::wstring(1, L'\0') + L"ignored"
    }) {
        assert(DecideServiceRollback(invalid, bare, exe) == Decision::Reject);
        assert(DecideServiceRollback(invalid, invalid, exe) == Decision::Reject);
    }
    assert(DecideServiceRollback(original, bare, L"") == Decision::Reject);
    assert(DecideServiceRollback(original, bare, exe + std::wstring(1, L'\0')) == Decision::Reject);
    assert(DecideServiceRollback(original, bare + std::wstring(1, L'\0'), exe) == Decision::Reject);
}

bool FakeCapture(const std::wstring& product, std::wstring& root)
{
    if (product != L"{11111111-1111-1111-1111-111111111111}") return false;
    root = L"C:\\ProgramData\\XISURA\\journal";
    return true;
}

DWORD FakeReparseAttributes(LPCWSTR path)
{
    return std::wstring(path) == L"C:\\redirect" ? FILE_ATTRIBUTE_DIRECTORY | FILE_ATTRIBUTE_REPARSE_POINT : FILE_ATTRIBUTE_DIRECTORY;
}

DWORD FakeReparseRoot(LPCWSTR path)
{
    auto value = std::wstring(path);
    if (value == L"C:\\") return FILE_ATTRIBUTE_DIRECTORY | FILE_ATTRIBUTE_REPARSE_POINT;
    if (value.find(L"control-execution.json") != std::wstring::npos) return FILE_ATTRIBUTE_NORMAL;
    return FILE_ATTRIBUTE_DIRECTORY;
}

int wmain(int argc, wchar_t** argv)
{
    TestRollbackDecision();
    if (argc == 2 && std::wstring(argv[1]) == L"--rollback-decision") return 0;
    const std::wstring exe = L"C:\\Program Files\\XISURA\\Jiaolong.Service.exe";
    std::wstring root;
    assert(ParseInstalledCommand(L"\"" + exe + L"\" --control-journal-root \"C:\\ProgramData\\XISURA\\journal\"", exe, root));
    assert(root == L"C:\\ProgramData\\XISURA\\journal");
    assert(ParseInstalledCommand(L"\"" + exe + L"\"", exe, root) && root.empty());
    for (const auto& command : std::initializer_list<std::wstring>{
        exe, L"\"" + exe + L"\" --other", L"\"" + exe + L"\" --control-journal-root \"C:\\journal\" --extra",
        L"\"" + exe + L"\" --control-journal-root \"%TEMP%\"", L"\"" + exe + L"\" --control-journal-root \"C:\\a\\..\\b\"",
        L"\"" + exe + L"\" --control-journal-root \"C:\\a:stream\"", L"\"C:\\Other\\Jiaolong.Service.exe\"",
        L"\"" + exe + L"\" --control-journal-root \"C:\\folder.\\journal\"", L"\"" + exe + L"\" --control-journal-root \"D:\\journal\"",
        L"\"" + exe + L"\" --control-journal-root \"C:\\journal\\\"", L"\"" + exe + L"\" --control-journal-root \"C:\\a\tb\""
    }) assert(!ParseInstalledCommand(command, exe, root));
    assert(argc == 5);
    assert(IsExpectedServiceConfiguration(SERVICE_WIN32_OWN_PROCESS, L"LocalSystem"));
    assert(!IsExpectedServiceConfiguration(SERVICE_WIN32_SHARE_PROCESS, L"LocalSystem"));
    assert(!IsExpectedServiceConfiguration(SERVICE_WIN32_OWN_PROCESS, L"LocalService"));
    assert(!IsExpectedServiceConfiguration(SERVICE_WIN32_OWN_PROCESS, nullptr));
    assert(!ServiceIsAbsent(L"JiaolongControlService"));
    assert(ServiceIsAbsent(L"XisuraMissing-11111111-1111-1111-1111-111111111111"));
    assert(!IsPlainJournalDirectory(L"C:\\redirect\\journal", FakeReparseAttributes));
    assert(!IsPlainJournalDirectory(L"C:\\normal\\journal", FakeReparseRoot));
    assert(!CaptureInstalledJournalRoot(L"{00000000-0000-0000-0000-000000000001}", root));
    std::wstring args;
    assert(BuildUpgradeJournalArguments(L"", FakeCapture, args) && args.empty());
    assert(BuildUpgradeJournalArguments(L"{11111111-1111-1111-1111-111111111111}", FakeCapture, args));
    assert(args == L"--control-journal-root \"C:\\ProgramData\\XISURA\\journal\"");
    assert(!BuildUpgradeJournalArguments(L"{11111111-1111-1111-1111-111111111111};{22222222-2222-2222-2222-222222222222}", FakeCapture, args));
    assert(!BuildUpgradeJournalArguments(L"{22222222-2222-2222-2222-222222222222}", FakeCapture, args));
    assert(CaptureInstalledJournalRoot(argv[2], root));
    assert(root == argv[3]);
    assert(CachedServiceArgumentsMatch(argv[2], root));
    assert(!CachedServiceArgumentsMatch(argv[2], L"C:\\not-the-original"));
    assert(!CachedServiceArgumentsMatch(L"{00000000-0000-0000-0000-000000000001}", root));
    MSIHANDLE session = 0;
    assert(MsiOpenPackageExW(argv[4], MSIOPENPACKAGEFLAGS_IGNOREMACHINESTATE, &session) == ERROR_SUCCESS);
    assert(MsiSetPropertyW(session, L"WIX_UPGRADE_DETECTED", argv[2]) == ERROR_SUCCESS);
    assert(CaptureUpgradeJournal(session) == ERROR_SUCCESS);
    wchar_t value[1024]{};
    DWORD length = static_cast<DWORD>(std::size(value));
    assert(MsiGetPropertyW(session, L"XISURA_SERVICE_ARGUMENTS", value, &length) == ERROR_SUCCESS);
    assert(std::wstring(value) == L"--control-journal-root \"" + std::wstring(argv[3]) + L"\"");
    assert(MsiSetPropertyW(session, L"DISABLEROLLBACK", L"1") == ERROR_SUCCESS);
    assert(CaptureUpgradeJournal(session) == ERROR_INSTALL_FAILURE);
    assert(MsiSetPropertyW(session, L"DISABLEROLLBACK", L"") == ERROR_SUCCESS);
    assert(MsiSetPropertyW(session, L"RollbackDisabled", L"1") == ERROR_SUCCESS);
    assert(CaptureUpgradeJournal(session) == ERROR_INSTALL_FAILURE);
    assert(MsiSetPropertyW(session, L"RollbackDisabled", L"") == ERROR_SUCCESS);
    assert(MsiSetPropertyW(session, L"WIX_UPGRADE_DETECTED", L"{11111111-1111-1111-1111-111111111111}") == ERROR_SUCCESS);
    assert(CaptureUpgradeJournal(session) == ERROR_INSTALL_FAILURE);
    assert(MsiSetPropertyW(session, L"WIX_UPGRADE_DETECTED", L"") == ERROR_SUCCESS);
    assert(CaptureUpgradeJournal(session) == ERROR_INSTALL_FAILURE);
    assert(MsiSetPropertyW(session, L"Installed", L"1") == ERROR_SUCCESS);
    assert(MsiSetPropertyW(session, L"ProductCode", argv[2]) == ERROR_SUCCESS);
    assert(CaptureUpgradeJournal(session) == ERROR_SUCCESS);
    assert(PrepareServiceRollback(session) == ERROR_SUCCESS);
    wchar_t rollback[1024]{};
    DWORD rollbackLength = static_cast<DWORD>(std::size(rollback));
    assert(MsiGetPropertyW(session, L"XISURA_ROLLBACK_IMAGE", rollback, &rollbackLength) == ERROR_SUCCESS);
    assert(std::wstring(rollback) == L"\"C:\\Program Files\\Jiaolong Control Center\\Jiaolong.Service.exe\" --control-journal-root \"" + std::wstring(argv[3]) + L"\"");
    assert(MsiSetPropertyW(session, L"RollbackDisabled", L"1") == ERROR_SUCCESS);
    assert(PrepareServiceRollback(session) == ERROR_INSTALL_FAILURE);
    assert(MsiSetPropertyW(session, L"RollbackDisabled", L"") == ERROR_SUCCESS);
    assert(MsiSetPropertyW(session, L"DISABLEROLLBACK", L"1") == ERROR_SUCCESS);
    assert(PrepareServiceRollback(session) == ERROR_INSTALL_FAILURE);
    assert(MsiSetPropertyW(session, L"DISABLEROLLBACK", L"") == ERROR_SUCCESS);
    assert(MsiSetPropertyW(session, L"ProductCode", L"{11111111-1111-1111-1111-111111111111}") == ERROR_SUCCESS);
    assert(PrepareServiceRollback(session) == ERROR_INSTALL_FAILURE);
    assert(MsiSetPropertyW(session, L"Installed", L"") == ERROR_SUCCESS);
    MsiCloseHandle(session);
    const std::wstring fixture = std::wstring(argv[1]) + L"\\journal-fixture-" + std::to_wstring(GetCurrentProcessId());
    assert(CreateDirectoryW(fixture.c_str(), nullptr));
    assert(!IsPlainJournalDirectory(fixture));
    const std::wstring journal = fixture + L"\\control-execution.json";
    HANDLE file = CreateFileW(journal.c_str(), GENERIC_WRITE, 0, nullptr, CREATE_NEW, FILE_ATTRIBUTE_NORMAL, nullptr);
    assert(file != INVALID_HANDLE_VALUE);
    CloseHandle(file);
    assert(IsPlainJournalDirectory(fixture));
    assert(DeleteFileW(journal.c_str()));
    assert(RemoveDirectoryW(fixture.c_str()));
    return 0;
}
