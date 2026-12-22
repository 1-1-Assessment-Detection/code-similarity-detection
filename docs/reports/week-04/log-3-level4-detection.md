# Bằng chứng 3 (Tuần 4): Bắt và giải thích các cặp Mức 4 (`*_L4`)

## 1. Bộ C++ (`dataset/cplusplus/problem_1/variants/*_L4.cpp` và `quicksort_L4.cpp`)

### `chatgpt_sub` vs `chatgpt_L4` (`problem_1`)
- **Lớp 1:** `40.6%` | **AI (3 lần):** `high / high / high` (3/3) | **Dòng bài A:** `14–17, 20–34, 36–44, 48–74, 76–96, 101–106, 114–153, 155–161`
- **Giải thích của AI:** Bài A và Bài B trùng gần như nguyên văn toàn bộ phần xử lý riêng của đề: clearSite với biến kept/keptThroughCurrent và move(pages[i]), topSites với ranking và lambda so sánh, getHost xử lý userInfo/port/IPv6, chỉ đổi tên biến (pages->records, current->cursor, getHost->getHostVal) và thêm biến rác junk1..junk11. Đoạn clearSite và đoạn xử lý port chỉ xuất hiện ở 2-3/35 bài (5,7% và 8,6%), nên không phải cách viết phổ biến. Vì phần lớn bài, kể cả phần đặc thù của đề, giống nhau chỉ khác tên biến, mức là high.

### `claude_sub` vs `claude_L4` (`problem_1`)
- **Lớp 1:** `42.1%` | **AI (3 lần):** `high / high / high` (3/3) | **Dòng bài A:** `24–50, 53–68, 71–85, 95–108, 112–122, 125–145, 150–163, 167–177, 180–205, 208–221, 224–245`
- **Giải thích của AI:** Bài A và Bài B trùng gần như nguyên văn toàn bộ phần xử lý riêng của đề: cùng cấu trúc danh sách liên kết đôi với Node, removeNode, freeAll, buildCounts/makeTally, getSite/extractHost (kể cả mẹo cắt "://", find_first_of("/?#"), xóa cổng và "www."), cùng thứ tự các bước và cùng chuỗi thông báo tiếng Việt; Bài B chỉ đổi tên biến (counts->tally, getSite->extractHost, removed->removedVal) và thêm biến rác junk. Đoạn getSite/extractHost chỉ xuất hiện ở 3/35 bài và removeNode ở 6/35 bài nên không phải cách viết phổ biến. Vì phần lớn bài, kể cả phần xử lý riêng của đề, giống nhau chỉ khác tên biến, mức là high.

### `deepseek_sub` vs `deepseek_L4` (`problem_1`)
- **Lớp 1:** `36.4%` | **AI (3 lần):** `high / high / high` (3/3) | **Dòng bài A:** `14–23, 26–53, 56–98, 101–150, 157–189`
- **Giải thích của AI:** Bài A và Bài B trùng gần như nguyên văn toàn bộ phần xử lý riêng của đề: visit (pages.erase(pages.begin() + current + 1, pages.end())), back, clearHistory với mảng ánh xạ oldToNew/remap và hai vòng tìm newCurrent, countVisits, topSites, searchPages, getSite/extractHost và buildCounts/makeTally, chỉ đổi tên biến (pages->records, current->cursor, getSite->extractHost) và đổi for thành while. Các đoạn đặc thù này chỉ xuất hiện ở 2-3/35 bài (5,7%-8,6%), không phải code mẫu hay thuật toán kinh điển, nên đây là trùng lặp gần nguyên văn chỉ khác tên biến.

### `gemini_sub` vs `gemini_L4` (`problem_1`)
- **Lớp 1:** `38.2%` | **AI (3 lần):** `high / high / high` (3/3) | **Dòng bài A:** `20–29, 32–47, 50–64, 67–110, 113–147, 152–171, 178–217`
- **Giải thích của AI:** Bài A và Bài B trùng gần như nguyên văn toàn bộ phần xử lý riêng của đề: cùng chuỗi bước trong clearSite (remaining, updatedIdx, deletedCount, mẹo `if (updatedIdx == -1 && !remaining.empty()) updatedIdx = 0;`), cùng thông báo tiếng Việt và cùng thứ tự hàm; Bài B chỉ đổi tên biến (currentIdxVal, targetDomainVal, tally) và thay for bằng while, thêm biến junk vô nghĩa. Các chi tiết đặc thù như `find_first_of("/?#:")` và mẹo cập nhật chỉ mục chỉ xuất hiện ở 3/35 bài (8,6%), nên không phải cách viết phổ biến. Vì phần lớn bài, kể cả phần riêng của đề, gần như y hệt sau khi bỏ khoảng trắng, mức là high.

### `grok_sub` vs `grok_L4` (`problem_1`)
- **Lớp 1:** `45.2%` | **AI (3 lần):** `high / high / high` (3/3) | **Dòng bài A:** `14–23, 26–41, 44–54, 57–100, 103–133, 138–153, 158–175`
- **Giải thích của AI:** Bài A và Bài B trùng gần như nguyên văn toàn bộ phần xử lý riêng của đề: visit (history.erase(history.begin() + current + 1, history.end())), clearSite (newHistory, visitCount[site]--, visitCount.erase(site)), topSites (sort theo a.second > b.second rồi a.first < b.first, min(3, ...)) và getDomain (cắt "://", '/', "www."), chỉ đổi tên biến (current->cursor, visitCount->visitCountVal) và đổi for thành while. Các đoạn đặc thù này chỉ xuất hiện ở 2/35 bài (5,7%), nên không phải cách viết phổ biến. Vì phần lớn bài, kể cả phần riêng của đề, giống nhau theo kiểu H1/H2 nên kết luận mức high.

### `quicksort_indi1` vs `quicksort_L4` (`quicksort`)
- **Lớp 1:** `27.7%` | **AI (3 lần):** `high / high / high` (3/3) | **Dòng bài A:** `7–18, 20–27, 29–46`
- **Giải thích của AI:** Bài A và Bài B trùng gần nguyên văn toàn bộ chương trình: cùng tách hàm partition/splitAroundPivot với biến pivot, boundary/writePos, cùng chuỗi bước swap(data[scan], data[boundary]) rồi swap(data[boundary], data[right]), cùng hàm đệ quy quickSortLomuto/sortLomuto và cùng main với điều kiện `if (!(cin >> n) || n < 0)` và vòng in `if (i > 0) cout << ' ';`. Bài B chỉ đổi tên biến, đổi for thành while và chèn các biến rác `junk1`, `junk2`, `junk3` cùng khối `auto tmpRes`/`tmpExit` vô nghĩa, còn chuỗi bước đặc thù giữ nguyên. Vì phần lớn bài, kể cả phần xử lý riêng của đề, gần như y hệt sau khi bỏ tên biến, mức là high.

## 2. Bộ Python (`dataset/python/problem_1/variants/*_L4.py`)

### `chatgpt_sub` vs `chatgpt_L4` (`problem_1`)
- **Lớp 1:** `12.9%` | **AI (3 lần):** `high / high / high` (3/3) | **Dòng bài A:** `37–58, 80–116, 118–123`
- **Giải thích của AI:** Bài A và Bài B trùng gần nguyên văn phần xử lý riêng của đề: clear_site dùng cùng mẹo nén mảng tại chỗ với biến kept/kept_through_current, cùng điều kiện `if self.current == 0 and self.pages: self.current = 1`, và _get_host/_extract_host lặp lại cùng chuỗi bước tách host (tìm separator trong ":/?#", xử lý "://", "//", rfind("@"), xử lý cổng với dấu "["). Các đoạn này chỉ xuất hiện ở 2-3/35 bài nên không phải cách viết phổ biến; phần xử lý riêng trùng gần như y hệt chỉ đổi tên biến nên mức là high.

### `claude_sub` vs `claude_L4` (`problem_1`)
- **Lớp 1:** `25.7%` | **AI (3 lần):** `high / high / high` (3/3) | **Dòng bài A:** `13–19, 25–41, 44–55, 58–69, 72–75, 79–90, 93–112, 116–128, 130–146, 149–160, 163–186`
- **Giải thích của AI:** Bài A và Bài B trùng gần như nguyên văn toàn bộ phần xử lý riêng của đề: cùng cấu trúc nút liên kết đôi (__slots__ với url/prev/next so với addr/before/after), cùng chuỗi bước visit/back/forward/list_pages/clear_site/_remove_node/_build_counts, chỉ đổi tên biến và đổi for thành while. Hàm tách tên miền _get_site/_site_of trùng từng dòng và chỉ xuất hiện ở 2/35 bài, nên không phải cách viết phổ biến. Vì phần lớn bài, kể cả phần đặc thù của đề, chỉ khác tên biến nên kết luận mức high.

### `deepseek_sub` vs `deepseek_L4` (`problem_1`)
- **Lớp 1:** `14.3%` | **AI (3 lần):** `high / high / high` (3/3) | **Dòng bài A:** `4–17, 43–74, 77–101, 105–112, 115–144`
- **Giải thích của AI:** Bài A và Bài B trùng gần như nguyên văn toàn bộ phần xử lý riêng của đề: clear_site với mảng ánh xạ old_to_new/remap và hai vòng tìm new_current, _extract_site/_parse_site với cùng chuỗi bước find("://"), vòng for separator in "/?#", cắt "www." và cắt ":", cùng _count_sites/_tally_sites và top_sites với ranked.sort(key=lambda item: (-item[1], item[0])). Chỉ khác tên biến (pages/entries, current/cursor, counts/tally) và đổi for thành while, nên theo quy tắc chiều ngược đây là mức high.

### `gemini_sub` vs `gemini_L4` (`problem_1`)
- **Lớp 1:** `11.8%` | **AI (3 lần):** `high / high / high` (3/3) | **Dòng bài A:** `17–20, 49–52, 56–84, 87–110, 114–128, 131–160`
- **Giải thích của AI:** Bài A và Bài B trùng gần như nguyên văn toàn bộ phần xử lý riêng của đề: cùng chuỗi bước trong clear_site (remaining/updated_idx/deleted_count, điều kiện index <= self.current_idx, mẹo updated_idx = 0 khi -1), cùng _extract_domain với vòng for separator in "/?#:" và cùng _build_site_counts/_tally_domains, chỉ đổi tên biến (history->timeline, current_idx->pointer) và for->while. Các đoạn này hiếm trong lớp (2-3/35 bài), nên không phải cách viết phổ biến; Bài B còn thêm các biến rác junk1..junk4 và if False để ngụy trang.
