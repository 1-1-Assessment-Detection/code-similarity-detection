namespace CodeSimilarity.Matching;

/// <summary>
/// Một vùng trong bài nộp trùng với template, cần che trước khi so sánh.
/// Dòng bắt đầu từ 1, cột bắt đầu từ 0; điểm kết thúc nằm ngay sau ký tự cuối của vùng.
/// </summary>
/// <param name="StartTokenIndex">Chỉ số token đầu (trong danh sách token bài nộp).</param>
/// <param name="EndTokenIndex">Chỉ số token cuối (bao gồm).</param>
public record TemplateRegion(
    int StartTokenIndex, int EndTokenIndex,
    int StartLine, int StartColumn,
    int EndLine, int EndColumn);
