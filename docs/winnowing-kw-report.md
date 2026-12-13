# Báo cáo thử lưới K/W cho Winnowing

Dữ liệu: bài 1 (C++), 5 bài gốc (chatgpt, claude, deepseek, gemini, grok), mỗi bài có 5 biến thể mức L0-L4, tổng 25 cặp (biến thể so với bài gốc của nó).
Đã che template trước khi so. Điểm = Jaccard của tập dấu vân tay (trung bình theo mức).
"Khác nguồn" = 10 cặp bài gốc khác nhau (5 AI cùng giải một đề, không ai chép ai).

## Lưới K/W (trích)

| K | W | L0 | L1 | L2 | L3 | L4 | Khác nguồn (TB) | Khác nguồn (Max) | Khoảng cách L4 - KhácMax |
|---|---|----|----|----|----|----|-----|-----|-----|
| 4 | 4 | 100% | 100% | 84% | 71% | 54% | 30% | 44% | 9% |
| 5 | 4 | 100% | 100% | 82% | 65% | 49% | 24% | 43% | 5% |
| 6 | 4 | 100% | 100% | 82% | 64% | 47% | 20% | 37% | 11% |
| **8** | **4** | 100% | 100% | 79% | 56% | 41% | 14% | 28% | 12% |
| 10 | 4 | 100% | 100% | 74% | 50% | 35% | 10% | 21% | 14% |
| 12 | 4 | 100% | 100% | 73% | 47% | 32% | 8% | 19% | 14% |

W gần như không ảnh hưởng kết quả (chênh 1-3%). K mới là số quyết định. Đã thử K = 3,4,5,6,8,10,12 và W = 2,4,6,8 (28 cặp).

**Đề xuất: K = 8, W = 4.** Bài khác nguồn trung bình chỉ 14% (cao nhất 28%), trong khi bài chép ở L4 vẫn còn 41%. K = 10-12 tách xa hơn nhưng điểm của bài chép bị kéo xuống thấp hơn nữa.

## Chi tiết 25 cặp tại K = 8, W = 4 và đánh giá của AI

Cột "AI" là mức trùng về logic/thuật toán do Claude ước lượng (xem lưu ý bên dưới).

| Biến thể | Mức | Winnowing (Jaccard) | Winnowing (chứa A trong B) | AI đánh giá |
|---|---|---|---|---|
| chatgpt_L0 | L0 | 100% | 100% | 100% |
| chatgpt_L1 | L1 | 100% | 100% | 100% |
| chatgpt_L2 | L2 | 81% | 89% | ~97% |
| chatgpt_L3 | L3 | 58% | 76% | ~93% |
| chatgpt_L4 | L4 | 40% | 67% | ~90% |
| claude_L0 | L0 | 100% | 100% | 100% |
| claude_L1 | L1 | 100% | 100% | 100% |
| claude_L2 | L2 | 89% | 93% | ~97% |
| claude_L3 | L3 | 60% | 76% | ~93% |
| claude_L4 | L4 | 42% | 67% | ~90% |
| deepseek_L0 | L0 | 100% | 100% | 100% |
| deepseek_L1 | L1 | 100% | 100% | 100% |
| deepseek_L2 | L2 | 72% | 85% | ~97% |
| deepseek_L3 | L3 | 50% | 69% | ~93% |
| deepseek_L4 | L4 | 37% | 63% | ~90% |
| gemini_L0 | L0 | 100% | 100% | 100% |
| gemini_L1 | L1 | 100% | 100% | 100% |
| gemini_L2 | L2 | 69% | 82% | ~97% |
| gemini_L3 | L3 | 50% | 69% | ~93% |
| gemini_L4 | L4 | 38% | 63% | ~90% |
| grok_L0 | L0 | 100% | 100% | 100% |
| grok_L1 | L1 | 100% | 100% | 100% |
| grok_L2 | L2 | 84% | 92% | ~97% |
| grok_L3 | L3 | 63% | 79% | ~93% |
| grok_L4 | L4 | 46% | 72% | ~90% |

**Lưu ý về cột AI:** Claude chỉ đọc kỹ cặp chatgpt_sub và chatgpt_L4; các cặp còn lại được ước lượng theo file nhãn (kỹ thuật che giấu đã dùng) cộng kết quả Winnowing, chưa đọc từng file. Đây là ước lượng, không phải số đo chính xác.

## Kết luận

- Winnowing đánh giá thấp bài đã bị ngụy trang: bài L4 thực chất vẫn là cùng một thuật toán nhưng Winnowing chỉ ra 37-46%.
- Dù vậy 41% vẫn cao hơn hẳn mức bài khác nguồn (trung bình 14%), nên vẫn đủ để gắn cờ "cần xem".
- Nên dùng Winnowing để lọc nhanh, rồi dùng AI xác nhận các cặp bị gắn cờ.
