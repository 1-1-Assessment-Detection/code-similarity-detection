namespace CodeSimilarity.CodeTokenizer;

/// <summary>
/// Một token của bài nộp. Tên biến/hàm/class đều được chuẩn hoá về Type = "ID".
/// Vị trí: dòng bắt đầu từ 1, cột bắt đầu từ 0; điểm kết thúc là vị trí ngay sau ký tự cuối của token.
/// </summary>
/// <param name="Type">Loại token (vd: "ID", "def", "(", "integer", "string_content").</param>
/// <param name="Text">Nội dung gốc trong file.</param>
/// <param name="Line">Dòng bắt đầu.</param>
/// <param name="Column">Cột bắt đầu.</param>
/// <param name="EndLine">Dòng kết thúc.</param>
/// <param name="EndColumn">Cột kết thúc.</param>
public record Token(string Type, string Text, int Line, int Column, int EndLine, int EndColumn);
