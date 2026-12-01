#pragma once
#include <string>
#include <windows.h>

bool ParseInstalledCommand(const std::wstring& command, const std::wstring& expectedExecutable, std::wstring& journalRoot);
bool IsPlainJournalDirectory(const std::wstring& journalRoot);
bool IsPlainJournalDirectory(const std::wstring& journalRoot, DWORD (*attributes)(LPCWSTR));
bool CaptureInstalledJournalRoot(const std::wstring& product, std::wstring& journalRoot);
bool IsExpectedServiceConfiguration(DWORD type, const wchar_t* account);
bool CachedServiceArgumentsMatch(const std::wstring& product, const std::wstring& journalRoot);
