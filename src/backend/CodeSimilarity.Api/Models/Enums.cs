namespace CodeSimilarity.Api.Models;

// Ánh xạ các kiểu enum của PostgreSQL (tên bên DB: scan_source, scan_language, scan_status, ai_status, risk_level)
public enum ScanSource { Api, Upload }
public enum ScanLanguage { Python, Cpp }
public enum ScanStatus { Queued, Processing, Done, Failed }
public enum AiStatus { Skipped, Pending, Done, Failed }
public enum RiskLevel { Low, Medium, High }
