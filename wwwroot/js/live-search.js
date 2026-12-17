/* ============================================================================
   BR05: AJAX LIVE SEARCH (fetch + DOMParser + Highlight <mark>) & XPATH RUNNER
   ============================================================================ */

(function () {
    const searchInput = document.getElementById("liveSearchInput");
    const tableBody = document.getElementById("liveSearchTableBody");
    const rawXmlOutput = document.getElementById("rawXmlOutput");
    const resultCountBadge = document.getElementById("resultCountBadge");
    const statusText = document.getElementById("searchStatusText");

    const xpathInput = document.getElementById("xpathExpressionInput");
    const runXPathBtn = document.getElementById("runXPathBtn");
    const xpathSummary = document.getElementById("xpathSummary");
    const xpathXmlOutput = document.getElementById("xpathXmlOutput");
    const xpathChipButtons = document.querySelectorAll(".xpath-chip");

    let debounceTimer = null;

    function escapeHtml(str) {
        return String(str ?? "")
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;")
            .replace(/'/g, "&#39;");
    }

    function escapeRegex(str) {
        return str.replace(/[.*+?^${}()|[\]\\]/g, "\\$&");
    }

    function highlightKeyword(text, keyword) {
        const safeText = escapeHtml(text);
        if (!keyword) return safeText;
        const regex = new RegExp(`(${escapeRegex(escapeHtml(keyword))})`, "gi");
        return safeText.replace(regex, '<mark class="hl">$1</mark>');
    }

    function formatCurrency(val) {
        const num = Number(val);
        if (Number.isNaN(num)) return val;
        return num.toLocaleString("vi-VN") + " đ";
    }

    function getTagText(parent, tagName) {
        const node = parent.getElementsByTagName(tagName)[0];
        return node ? (node.textContent || "") : "";
    }

    async function performLiveSearch(query) {
        const trimmed = (query || "").trim();
        if (statusText) statusText.textContent = "Đang gọi GET /api/sach/search-xml...";

        try {
            const url = `/api/sach/search-xml?q=${encodeURIComponent(trimmed)}`;
            const response = await fetch(url, {
                headers: { "Accept": "application/xml" }
            });

            if (!response.ok) {
                throw new Error(`HTTP ${response.status}`);
            }

            const xmlText = await response.text();

            // Hiển thị mã XML gốc song song bên phải
            if (rawXmlOutput) {
                rawXmlOutput.textContent = xmlText;
            }

            // Phân tích XML bằng DOMParser
            const parser = new DOMParser();
            const xmlDoc = parser.parseFromString(xmlText, "application/xml");
            const parseError = xmlDoc.getElementsByTagName("parsererror");
            if (parseError.length > 0) {
                throw new Error("DOMParser không thể phân tích dữ liệu XML trả về.");
            }

            const sachNodes = xmlDoc.getElementsByTagName("Sach");
            if (resultCountBadge) {
                resultCountBadge.textContent = `${sachNodes.length} kết quả`;
            }
            if (statusText) {
                statusText.textContent = `GET ${url} • Content-Type: application/xml • Đã phân tích bằng DOMParser`;
            }

            if (!tableBody) return;

            if (sachNodes.length === 0) {
                tableBody.innerHTML = `
                    <tr>
                        <td colspan="6" class="text-center" style="padding:24px; color:#5B6B82;">
                            Không tìm thấy đầu sách nào khớp với từ khóa "<strong>${escapeHtml(trimmed)}</strong>".
                        </td>
                    </tr>`;
                return;
            }

            let html = "";
            for (let i = 0; i < sachNodes.length; i++) {
                const s = sachNodes[i];
                const maSach = s.getAttribute("MaSach") || "";
                const maTheLoai = s.getAttribute("MaTheLoai") || "";
                const tenTheLoai = getTagText(s, "TenTheLoai");
                const tenSach = getTagText(s, "TenSach");
                const tacGia = getTagText(s, "TacGia");
                const nhaXuatBan = getTagText(s, "NhaXuatBan");
                const namXB = getTagText(s, "NamXB");
                const isbn = getTagText(s, "ISBN");
                const donGia = getTagText(s, "DonGia");
                const soLuongTon = parseInt(getTagText(s, "SoLuongTon"), 10) || 0;
                const trangThaiKho = getTagText(s, "TrangThaiKho");
                const isSapHet = soLuongTon < 5;

                html += `
                    <tr>
                        <td><span class="code-pill">${highlightKeyword(maSach, trimmed)}</span></td>
                        <td>
                            <div class="book-title">${highlightKeyword(tenSach, trimmed)}</div>
                            <div class="book-meta">ISBN: ${highlightKeyword(isbn, trimmed)} • Năm ${escapeHtml(namXB)}</div>
                        </td>
                        <td><span class="badge badge-soft">${escapeHtml(maTheLoai)} — ${highlightKeyword(tenTheLoai, trimmed)}</span></td>
                        <td>
                            <div>${highlightKeyword(tacGia, trimmed)}</div>
                            <div class="book-meta">${escapeHtml(nhaXuatBan)}</div>
                        </td>
                        <td class="text-right fw-bold">${formatCurrency(donGia)}</td>
                        <td>
                            <span class="stock-num ${isSapHet ? "stock-low" : "stock-ok"}">${soLuongTon}</span>
                            <div style="margin-top:4px;">
                                <span class="badge ${isSapHet ? "badge-danger" : "badge-success"}">${escapeHtml(trangThaiKho)}</span>
                            </div>
                        </td>
                    </tr>`;
            }

            tableBody.innerHTML = html;
        } catch (err) {
            if (tableBody) {
                tableBody.innerHTML = `<tr><td colspan="6" style="color:#C62828;">Lỗi tìm kiếm: ${escapeHtml(err.message)}</td></tr>`;
            }
            if (statusText) statusText.textContent = `Lỗi: ${err.message}`;
        }
    }

    async function executeXPathQuery(expr) {
        const cleanExpr = (expr || "").trim();
        if (!cleanExpr) return;

        if (xpathInput) xpathInput.value = cleanExpr;
        if (xpathSummary) {
            xpathSummary.innerHTML = `Đang thực thi XPath: <code>${escapeHtml(cleanExpr)}</code>...`;
        }

        try {
            const resp = await fetch(`/api/sach/xpath?expr=${encodeURIComponent(cleanExpr)}`);
            const data = await resp.json();

            if (!resp.ok || !data.success) {
                if (xpathSummary) {
                    xpathSummary.innerHTML = `<span class="badge badge-danger">Lỗi XPath</span> ${escapeHtml(data.error || "Không hợp lệ")}`;
                }
                if (xpathXmlOutput) xpathXmlOutput.textContent = data.error || "";
                return;
            }

            if (xpathSummary) {
                const valuePreview = data.resultType !== "NodeSet" && data.items && data.items.length > 0
                    ? ` • Giá trị tính toán: <strong style="color:#0B2E6B; font-size:15px;">${escapeHtml(data.items[0])}</strong>`
                    : "";
                xpathSummary.innerHTML = `<span class="badge badge-success">Thành công</span> Kiểu: <strong>${escapeHtml(data.resultType)}</strong> • Số kết quả: <strong>${data.count}</strong>${valuePreview}`;
            }

            if (xpathXmlOutput) {
                xpathXmlOutput.textContent = data.formattedXml || "";
            }
        } catch (err) {
            if (xpathSummary) {
                xpathSummary.innerHTML = `<span class="badge badge-danger">Lỗi kết nối</span> ${escapeHtml(err.message)}`;
            }
        }
    }

    if (searchInput) {
        searchInput.addEventListener("input", function () {
            clearTimeout(debounceTimer);
            const value = searchInput.value;
            debounceTimer = setTimeout(() => {
                performLiveSearch(value);
            }, 250);
        });

        // Tải toàn bộ danh mục lần đầu
        performLiveSearch(searchInput.value);
    }

    if (runXPathBtn && xpathInput) {
        runXPathBtn.addEventListener("click", function () {
            executeXPathQuery(xpathInput.value);
        });

        xpathInput.addEventListener("keydown", function (e) {
            if (e.key === "Enter") {
                e.preventDefault();
                executeXPathQuery(xpathInput.value);
            }
        });
    }

    xpathChipButtons.forEach((btn) => {
        btn.addEventListener("click", function () {
            xpathChipButtons.forEach((b) => b.classList.remove("active"));
            btn.classList.add("active");
            const expr = btn.getAttribute("data-xpath");
            executeXPathQuery(expr);
        });
    });

    // Chạy mặc định XP01 khi mở trang
    if (xpathChipButtons.length > 0) {
        const firstExpr = xpathChipButtons[0].getAttribute("data-xpath");
        if (firstExpr) {
            xpathChipButtons[0].classList.add("active");
            executeXPathQuery(firstExpr);
        }
    }
})();
