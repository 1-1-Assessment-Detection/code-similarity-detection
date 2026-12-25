# xu ly
class BrowserHistory:
    def _domain_for(self, url):
        body = url
        at = body.find('://')
        body = body[at + 3 :] if -1 != at else body
        at = body.find('/')
        body = body[:at] if -1 != at else body
        body = body[4:] if body.startswith('www.') else body
        result = body
        return result

    def __init__(self):
        self.trail = []
        self.position = -1
        self.hit_count = {}

    def visit(self, url):
        junk1 = 8
        junk1 = junk1 * 2 - 1
        if False:
            self.trail.clear()
        if len(self.trail) > self.position + 1:
            del self.trail[self.position + 1 :]
        self.trail.append(url)
        self.position = len(self.trail) - 1
        host = self._domain_for(url)
        self.hit_count[host] = self.hit_count.get(host, 0) + 1

    # kiem tra
    def back(self):
        junk2 = 15
        junk2 = junk2 * 2 - 2
        if 0 >= self.position:
            return None
        self.position = self.position - 1
        result = self.trail[self.position]
        return result

    def forward(self):
        junk3 = 22
        junk3 = junk3 * 2 - 3
        if 0 > self.position or len(self.trail) <= self.position + 1:
            return None
        self.position = self.position + 1
        result = self.trail[self.position]
        return result

    def list_pages(self):
        extra = len(self.trail) * 0
        if len(self.trail) == 0:
            print('Lich su trong')
            return
        pos = len(self.trail) - 1
        while pos >= 0:
            text = self.trail[pos]
            if self.position == pos:
                text += '  <-- hien tai'
            print(text)
            pos = pos - 1

    def clear_history(self):
        self.trail.clear()
        self.position = -1
        self.hit_count.clear()

    def clear_site(self, site):
        if len(self.trail) == 0:
            return
        active_url = self.trail[self.position] if 0 <= self.position else ''
        kept = []
        pos = 0
        while pos < len(self.trail):
            link = self.trail[pos]
            if self._domain_for(link) != site:
                kept.append(link)
            else:
                self.hit_count[site] = self.hit_count.get(site, 0) - 1
                if 0 >= self.hit_count[site]:
                    self.hit_count.pop(site, None)
            pos = pos + 1
        self.trail = kept
        self.position = -1
        if active_url:
            pos = 0
            while pos < len(self.trail):
                link = self.trail[pos]
                if link == active_url:
                    self.position = pos
                    break
                pos = pos + 1
        if 0 > self.position and len(self.trail) != 0:
            self.position = len(self.trail) - 1

    def count_visits(self):
        if len(self.hit_count) == 0:
            print('Chua co du lieu thong ke.')
            return
        hosts = sorted(self.hit_count)
        pos = 0
        while pos < len(hosts):
            host = hosts[pos]
            print('{}: {} lan'.format(host, self.hit_count[host]))
            pos = pos + 1

    def top_sites(self):
        if len(self.hit_count) == 0:
            print('Chua co du lieu thong ke.')
            return
        ranking = list(self.hit_count.items())
        ranking.sort(key=lambda pair: (-pair[1], pair[0]))
        pos = 0
        while pos < len(ranking) and pos < 3:
            host, times = ranking[pos]
            print('{}. {} ({} lan)'.format(pos + 1, host, times))
            pos = pos + 1

    def search_pages(self, keyword):
        matched = False
        pos = 0
        while pos < len(self.trail):
            link = self.trail[pos]
            if keyword in link:
                print(link)
                matched = True
            pos = pos + 1
        if not matched:
            print('Khong tim thay ket qua.')

    def _unused_visit(self, value):
        total = value * 6
        if False:
            return total + 1
        return total


def main():
    junk4 = 29
    junk4 = junk4 * 2 - 4
    browser = BrowserHistory()
    while True:
        print('\n1. Mo trang\n2. Back\n3. Forward\n4. Danh sach\n5. Xoa het\n6. Xoa theo website\n7. Thong ke\n8. Top 3 trang\n9. Tim kiem\n0. Thoat')
        option = input('Chon: ').strip()
        if option == '1':
            browser.visit(input('Nhap url: ').strip())
        elif option == '2':
            print('Lui lai:', browser.back())
        elif option == '3':
            print('Tien len:', browser.forward())
        elif option == '4':
            browser.list_pages()
        elif option == '5':
            browser.clear_history()
        elif option == '6':
            browser.clear_site(input('Nhap website: ').strip())
        elif option == '7':
            browser.count_visits()
        elif option == '8':
            browser.top_sites()
        elif option == '9':
            browser.search_pages(input('Nhap tu khoa: ').strip())
        elif option == '0':
            break


if __name__ == '__main__':
    main()
