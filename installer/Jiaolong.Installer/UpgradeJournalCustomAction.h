#pragma once
#include <string>

bool BuildUpgradeJournalArguments(const std::wstring& product,
    bool (*capture)(const std::wstring&, std::wstring&), std::wstring& arguments);
bool ServiceIsAbsent(const std::wstring& serviceName);

enum class ServiceRollbackDecision { Reject, Unchanged, Restore };
// verifiedExecutable must come from the installed component, not rollback input.
ServiceRollbackDecision DecideServiceRollback(const std::wstring& originalImage,
    const std::wstring& currentImage, const std::wstring& verifiedExecutable);
