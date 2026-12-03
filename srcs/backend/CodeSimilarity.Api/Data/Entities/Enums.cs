namespace CodeSimilarity.Api.Data.Entities;

public enum ScanSource
{
    Api,
    Upload
}

public enum ScanLanguage
{
    Python,
    Cpp
}

public enum ScanStatus
{
    Queued,
    Processing,
    Done,
    Failed
}

public enum AiStatus
{
    Skipped,
    Pending,
    Done,
    Failed
}

public enum RiskLevel
{
    Low,
    Medium,
    High
}
