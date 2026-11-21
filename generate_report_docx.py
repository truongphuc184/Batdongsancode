# -*- coding: utf-8 -*-
"""
Script biên soạn Báo cáo Kỹ thuật Đồ án Website Bất động sản
Định dạng file Word (.docx) chuyên nghiệp chuẩn học thuật (Times New Roman, Bảng biểu, Box highlight).
"""

import os
import docx
from docx import Document
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_ALIGN_VERTICAL
from docx.oxml import OxmlElement, parse_xml
from docx.oxml.ns import nsdecls, qn

def set_cell_margins(cell, top=100, bottom=100, left=150, right=150):
    """Thiết lập padding cho ô trong bảng"""
    tcPr = cell._tc.get_or_add_tcPr()
    tcMar = OxmlElement('w:tcMar')
    for m, val in [('top', top), ('bottom', bottom), ('left', left), ('right', right)]:
        node = OxmlElement(f'w:{m}')
        node.set(qn('w:w'), str(val))
        node.set(qn('w:type'), 'dxa')
        tcMar.append(node)
    tcPr.append(tcMar)

def set_cell_background(cell, hex_color):
    """Tô màu nền cho ô trong bảng"""
    shading_elm = parse_xml(f'<w:shd {nsdecls("w")} w:fill="{hex_color}"/>')
    cell._tc.get_or_add_tcPr().append(shading_elm)

def style_table(table, col_widths, header_bg="1B365D", alt_bg="F8FAFC"):
    """Format bảng đẹp mắt chuẩn tài liệu kỹ thuật"""
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    for i, row in enumerate(table.rows):
        # Thiết lập lặp header khi qua trang mới
        trPr = row._tr.get_or_add_trPr()
        if i == 0:
            trPr.append(parse_xml(f'<w:tblHeader {nsdecls("w")}/>'))
        
        for j, cell in enumerate(row.cells):
            cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
            set_cell_margins(cell, top=120, bottom=120, left=140, right=140)
            if col_widths and j < len(col_widths):
                cell.width = col_widths[j]
            if i == 0:
                set_cell_background(cell, header_bg)
                for paragraph in cell.paragraphs:
                    paragraph.alignment = WD_ALIGN_PARAGRAPH.CENTER
                    for run in paragraph.runs:
                        run.font.bold = True
                        run.font.color.rgb = RGBColor(255, 255, 255)
                        run.font.name = "Times New Roman"
                        run.font.size = Pt(10.5)
            else:
                if i % 2 == 0:
                    set_cell_background(cell, alt_bg)
                for paragraph in cell.paragraphs:
                    for run in paragraph.runs:
                        run.font.name = "Times New Roman"
                        run.font.size = Pt(10)

def add_callout_box(doc, title, content_lines, border_color="2A52BE", bg_color="F1F5F9"):
    """Tạo hộp ghi chú / thuật toán nổi bật với viền trái màu đậm"""
    table = doc.add_table(rows=1, cols=1)
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    cell = table.cell(0, 0)
    set_cell_margins(cell, top=140, bottom=140, left=200, right=160)
    set_cell_background(cell, bg_color)
    
    # Thiết lập viền: chỉ viền trái đậm
    tcPr = cell._tc.get_or_add_tcPr()
    borders = parse_xml(f'''
        <w:tcBorders {nsdecls("w")}>
            <w:top w:val="none"/>
            <w:left w:val="single" w:sz="36" w:space="0" w:color="{border_color}"/>
            <w:bottom w:val="none"/>
            <w:right w:val="none"/>
        </w:tcBorders>
    ''')
    tcPr.append(borders)
    
    p = cell.paragraphs[0]
    p.paragraph_format.space_before = Pt(2)
    p.paragraph_format.space_after = Pt(4)
    run_t = p.add_run(f"📌 {title}\n")
    run_t.font.name = "Times New Roman"
    run_t.font.bold = True
    run_t.font.size = Pt(11)
    run_t.font.color.rgb = RGBColor(27, 54, 93)
    
    for line in content_lines:
        p2 = cell.add_paragraph()
        p2.paragraph_format.space_before = Pt(0)
        p2.paragraph_format.space_after = Pt(2)
        run_c = p2.add_run(line)
        run_c.font.name = "Times New Roman"
        run_c.font.size = Pt(10)
        run_c.font.color.rgb = RGBColor(30, 41, 59)
    doc.add_paragraph() # Khoảng trống

def create_report_document(output_path):
    doc = Document()
    
    # Cấu hình lề trang (A4 chuẩn: Top/Bottom 2.5cm, Left 3cm, Right 2cm)
    for section in doc.sections:
        section.top_margin = Inches(0.98)     # ~2.5 cm
        section.bottom_margin = Inches(0.98)  # ~2.5 cm
        section.left_margin = Inches(1.18)    # ~3.0 cm
        section.right_margin = Inches(0.79)   # ~2.0 cm
    
    # =========================================================================
    # TRANG BÌA (COVER PAGE)
    # =========================================================================
    p_univ = doc.add_paragraph()
    p_univ.alignment = WD_ALIGN_PARAGRAPH.CENTER
    r_u1 = p_univ.add_run("BỘ GIÁO DỤC VÀ ĐÀO TẠO\nTRƯỜNG ĐẠI HỌC CÔNG NGHỆ\n")
    r_u1.font.name = "Times New Roman"
    r_u1.font.bold = True
    r_u1.font.size = Pt(13)
    r_u1.font.color.rgb = RGBColor(27, 54, 93)
    
    r_u2 = p_univ.add_run("KHOA CÔNG NGHỆ THÔNG TIN & HỆ THỐNG THÔNG TIN\n-------------------***-------------------\n\n\n\n")
    r_u2.font.name = "Times New Roman"
    r_u2.font.size = Pt(11)
    
    p_title = doc.add_paragraph()
    p_title.alignment = WD_ALIGN_PARAGRAPH.CENTER
    r_t1 = p_title.add_run("BÁO CÁO PHÂN TÍCH THIẾT KẾ HỆ THỐNG & ĐẶC TẢ PHẦN MỀM\n")
    r_t1.font.name = "Times New Roman"
    r_t1.font.bold = True
    r_t1.font.size = Pt(16)
    r_t1.font.color.rgb = RGBColor(27, 54, 93)
    
    r_t2 = p_title.add_run("ĐỀ TÀI:\nWEBSITE BẤT ĐỘNG SẢN THƯƠNG MẠI ĐIỆN TỬ\nTÍCH HỢP ĐỊNH DANH PROPERTYFINGERPRINT (SHA-256),\nQUY TRÌNH XÁC MINH DANH TÍNH KYC 2 LỚP & CRM TIẾP NHẬN LEADS\n\n\n")
    r_t2.font.name = "Times New Roman"
    r_t2.font.bold = True
    r_t2.font.size = Pt(14)
    r_t2.font.color.rgb = RGBColor(42, 82, 190)
    
    p_info = doc.add_paragraph()
    p_info.alignment = WD_ALIGN_PARAGRAPH.LEFT
    p_info.paragraph_format.left_indent = Inches(1.5)
    
    info_lines = [
        ("Học phần / Đồ án:", " Phát triển Ứng dụng Web / Đồ án Tốt nghiệp"),
        ("Kiến trúc hệ thống:", " .NET 9 Web API (C#) + SQL Server 2022 + RESTful API"),
        ("Frontend Client:", " Single Page Application (HTML5, Tailwind CSS, Vanilla JS)"),
        ("Sinh viên thực hiện:", " Nhóm tác giả Đồ án Bất động sản"),
        ("Giảng viên hướng dẫn:", " TS. Giảng viên Chấm phản biện"),
        ("Thời gian thực hiện:", " Học kỳ 1 - Năm học 2026 - 2027")
    ]
    for label, val in info_lines:
        r_lbl = p_info.add_run(label)
        r_lbl.font.name = "Times New Roman"
        r_lbl.font.bold = True
        r_lbl.font.size = Pt(11)
        r_val = p_info.add_run(f"{val}\n")
        r_val.font.name = "Times New Roman"
        r_val.font.size = Pt(11)
        
    p_foot = doc.add_paragraph()
    p_foot.alignment = WD_ALIGN_PARAGRAPH.CENTER
    r_ft = p_foot.add_run("\n\n\n\nHÀ NỘI - NĂM 2026")
    r_ft.font.name = "Times New Roman"
    r_ft.font.bold = True
    r_ft.font.size = Pt(12)
    
    doc.add_page_break()
    
    # =========================================================================
    # HÀM TRỢ GIÚP TIÊU ĐỀ
    # =========================================================================
    def add_h1(text):
        h = doc.add_paragraph()
        h.paragraph_format.space_before = Pt(16)
        h.paragraph_format.space_after = Pt(6)
        h.paragraph_format.keep_with_next = True
        run = h.add_run(text)
        run.font.name = "Times New Roman"
        run.font.bold = True
        run.font.size = Pt(15)
        run.font.color.rgb = RGBColor(27, 54, 93)
        return h

    def add_h2(text):
        h = doc.add_paragraph()
        h.paragraph_format.space_before = Pt(12)
        h.paragraph_format.space_after = Pt(4)
        h.paragraph_format.keep_with_next = True
        run = h.add_run(text)
        run.font.name = "Times New Roman"
        run.font.bold = True
        run.font.size = Pt(13)
        run.font.color.rgb = RGBColor(42, 82, 190)
        return h

    def add_h3(text):
        h = doc.add_paragraph()
        h.paragraph_format.space_before = Pt(8)
        h.paragraph_format.space_after = Pt(2)
        h.paragraph_format.keep_with_next = True
        run = h.add_run(text)
        run.font.name = "Times New Roman"
        run.font.bold = True
        run.font.size = Pt(11.5)
        run.font.color.rgb = RGBColor(51, 65, 85)
        return h

    def add_body(text, bold_prefix=None, italic=False):
        p = doc.add_paragraph()
        p.paragraph_format.space_before = Pt(0)
        p.paragraph_format.space_after = Pt(4)
        p.paragraph_format.line_spacing = 1.15
        if bold_prefix:
            rb = p.add_run(bold_prefix)
            rb.font.name = "Times New Roman"
            rb.font.bold = True
            rb.font.size = Pt(11)
            rb.font.color.rgb = RGBColor(30, 41, 59)
        rt = p.add_run(text)
        rt.font.name = "Times New Roman"
        rt.font.size = Pt(11)
        rt.font.italic = italic
        rt.font.color.rgb = RGBColor(51, 65, 85)
        return p

    # =========================================================================
    # LỜI MỞ ĐẦU & TỔNG QUAN
    # =========================================================================
    add_h1("TỔNG QUAN HỆ THỐNG SÀN GIAO DỊCH BẤT ĐỘNG SẢN")
    add_body(
        "Thị trường thương mại điện tử bất động sản tại Việt Nam hiện đang đối mặt với 3 thách thức cốt lõi: "
        "(1) Tình trạng tin đăng rác, tin ảo lặp đi lặp lại do cùng một căn nhà bị nhiều môi giới hoặc cùng một chủ nhà đăng tải nhiều lần gây nhiễu loạn thị trường; "
        "(2) Người đăng tin mạo danh, thiếu uy tín pháp lý, không được thẩm định danh tính dẫn đến rủi ro lừa đảo tiền cọc; "
        "(3) Thiếu công cụ quản lý khách hàng tiềm năng (CRM Mini) gắn liền với tin đăng, khiến người bán và môi giới bỏ lỡ các liên hệ từ người mua/thuê có nhu cầu thực tế."
    )
    add_body(
        "Dự án 'Website Bất động sản' được thiết kế và triển khai trên nền tảng .NET 9 Web API hiện đại, kết hợp cơ sở dữ liệu quan hệ SQL Server 2022 và giao diện người dùng Single Page Application (SPA). Hệ thống giải quyết triệt để 3 thách thức trên thông qua 3 trụ cột kỹ thuật:",
        bold_prefix="Mục tiêu cốt lõi của đề tài: "
    )
    add_body("1. Thuật toán PropertyFingerprint (SHA-256): Tự động chuẩn hóa địa chỉ Unicode FormD và băm dữ liệu địa chỉ + thông số hình học (diện tích, phòng ngủ) thành chuỗi định danh duy nhất, chống trùng lặp thực thể BĐS, tự động gom nhóm liên kết giữa tin Bán và tin Cho thuê.", bold_prefix="• ")
    add_body("2. Quy trình Xác minh Danh tính KYC 2 lớp: Bắt buộc xác thực SĐT và thẩm định CCCD/Mã số thuế trước khi cấp quyền đăng tin, phân tách chặt chẽ quyền hạn giữa Người mua/thuê (Buyer/Tenant) và Người đăng tin (Seller/Landlord/Agent).", bold_prefix="• ")
    add_body("3. Phân hệ CRM Tiếp nhận Leads & Gợi ý Thông minh: Tự động hóa tiếp nhận lịch hẹn xem nhà thực tế, phản hồi hai chiều và thuật toán gợi ý 'Bất động sản tương tự' dựa trên khoảng cách giá trị và độ lệch diện tích.", bold_prefix="• ")

    # =========================================================================
    # PHẦN 1: ĐẶC TẢ YÊU CẦU HỆ THỐNG (SRS)
    # =========================================================================
    add_h1("PHẦN 1: ĐẶC TẢ YÊU CẦU HỆ THỐNG (SYSTEM REQUIREMENTS SPECIFICATION - SRS)")
    
    add_h2("1.1. Bảng Phân Tích Tác Nhân Hệ Thống (Actors)")
    add_body("Hệ thống định nghĩa 4 nhóm tác nhân tham gia tương tác với các quyền hạn nghiệp vụ được phân tách rõ ràng:")

    actors_table = doc.add_table(rows=5, cols=4)
    actors_headers = ["Tác nhân (Actor)", "Mã định danh", "Mô tả vai trò", "Quyền hạn chính trên hệ thống"]
    for j, h in enumerate(actors_headers):
        actors_table.cell(0, j).text = h
    
    actors_data = [
        ("Khách vãng lai\n(Guest)", "ACT-01", "Người dùng chưa đăng nhập tài khoản trên hệ thống.", 
         "- Xem danh sách tin BĐS đã duyệt (Approved).\n- Sử dụng bộ lọc đa tiêu chí, thanh Quick Filter Chips.\n- Xem chi tiết tin đăng, gợi ý BĐS tương tự.\n- Đăng ký tài khoản và Đăng nhập."),
        ("Người mua / Thuê\n(Buyer / Tenant)", "ACT-02", "Người dùng đã đăng ký với vai trò Người mua hoặc Người thuê.", 
         "- Kế thừa toàn bộ quyền của Khách vãng lai.\n- Lưu tin BĐS vào danh sách Yêu thích cá nhân.\n- Gửi yêu cầu tư vấn / Đặt lịch hẹn xem nhà (Lead).\n- Xem phản hồi lịch hẹn từ chủ tin đăng.\n- Đổi vai trò hoặc nộp hồ sơ KYC để nâng cấp quyền đăng tin."),
        ("Người đăng tin\n(Seller / Landlord / Agent)", "ACT-03", "Người bán chính chủ, Người cho thuê hoặc Chuyên viên môi giới BĐS đã xác minh KYC.", 
         "- Kế thừa toàn bộ quyền của Buyer/Tenant.\n- Đăng tin Bán (Sale), Cho thuê (Rent) theo vai trò.\n- Quản lý vòng đời tin đăng: Đánh dấu Đã bán (Sold), Đã cho thuê (Rented).\n- Đẩy tin VIP ưu tiên hiển thị (trừ lượt RemainingPushes).\n- Quản lý danh sách khách hàng CRM Leads, gửi phản hồi."),
        ("Quản trị viên\n(Admin)", "ACT-04", "Người quản trị vận hành toàn bộ hệ thống sàn BĐS.", 
         "- Toàn quyền kiểm duyệt tin đăng (Duyệt / Từ chối kèm lý do).\n- Thẩm định hồ sơ KYC 3 trạng thái (Pending, Approved, Rejected).\n- Xử lý Báo cáo vi phạm (Reports) từ người dùng.\n- Quản trị danh sách người dùng (Khóa / Mở khóa tài khoản).\n- Theo dõi thống kê toàn sàn.")
    ]
    for i, row in enumerate(actors_data):
        for j, val in enumerate(row):
            actors_table.cell(i+1, j).text = val
    style_table(actors_table, [Inches(1.3), Inches(0.9), Inches(2.0), Inches(2.8)])

    add_h2("1.2. Bảng Yêu Cầu Chức Năng (Functional Requirements - FR)")
    add_body("Toàn bộ các phân hệ chức năng của hệ thống được mã hóa từ FR-01 đến FR-10:")

    fr_table = doc.add_table(rows=11, cols=4)
    fr_headers = ["Mã YC", "Phân hệ chức năng", "Mô tả chi tiết yêu cầu", "Tác nhân liên quan"]
    for j, h in enumerate(fr_headers):
        fr_table.cell(0, j).text = h
    
    fr_data = [
        ("FR-01", "Xác thực & Phân quyền\n(Auth & RBAC)", 
         "Đăng ký, Đăng nhập, Quản lý Token JWT (HMAC-SHA256, hạn 60 phút). Băm mật khẩu bằng thuật toán BCrypt độ phức tạp work factor = 11. Hỗ trợ cơ chế Multi-role dạng Bitmask Flags: Buyer (1), Tenant (2), Seller (4), Landlord (8), Agent (16), Admin (64). Chuyển đổi vai trò linh hoạt mà không cần tạo email mới.", "All Actors"),
        
        ("FR-02", "Xác minh Danh tính\n(KYC 2 lớp)", 
         "Bảo đảm an toàn pháp lý cho sàn. Lớp 1: Bắt buộc xác thực Số điện thoại (PhoneVerified = true). Lớp 2: Tải ảnh 2 mặt CCCD, số CCCD, Mã số thuế cá nhân/DN, Chứng chỉ hành nghề môi giới (đối với Agent). Trạng thái hồ sơ: Pending -> Admin xét duyệt -> Approved (mở khóa quyền đăng tin) hoặc Rejected (lưu KycRejectReason và cho phép nộp lại).", "Buyer, Tenant, Admin"),
        
        ("FR-03", "Tìm kiếm & Lọc\n(Search & Filter)", 
         "Tìm kiếm BĐS theo từ khóa (tiêu đề, địa chỉ, quận huyện). Bộ lọc nâng cao đa tiêu chí: Loại giao dịch (Bán/Thuê), Tỉnh/Thành phố, Quận/Huyện, Khoảng giá (<2 tỷ, 2-5 tỷ, 5-10 tỷ, >20 tỷ), Khoảng diện tích (<50m2, 50-100m2, >200m2), Số phòng ngủ, 8 Hướng nhà chính. Tích hợp thanh gợi ý nhanh 'Quick Filter Chips' cuộn ngang.", "Guest, All Users"),
        
        ("FR-04", "Chi tiết & Gợi ý\n(Detail & Similar)", 
         "Hiển thị chi tiết tin đăng: Thư viện ảnh trượt, giá, diện tích, thông số pháp lý, thông tin chủ tin đăng kèm avatar và SĐT liên hệ. Section 'Bất động sản tương tự': Ranking ưu tiên cùng Type, cùng City, cùng District, sắp xếp theo min[ABS(Price - current) + ABS(Area - current)], loại trừ tin trùng thực thể PropertyFingerprint.", "Guest, All Users"),
        
        ("FR-05", "Đăng tin & Chống trùng\n(SHA-256 Fingerprint)", 
         "Form đăng tin tách biệt 2 Tab lớn Bán & Cho thuê, phân quyền theo vai trò. Kiểm tra ràng buộc bắt buộc (Title 10-200 ký tự, Price >= 1tr, Area > 0, tối thiểu 1 ảnh). Tự động tính PropertyFingerprint = SHA256(City + District + Address + Round(Area) + Bedrooms). Chặn trùng lặp với mã lỗi 409 Conflict nếu cùng chủ tin đã có tin hoạt động.", "Seller, Landlord, Agent"),
        
        ("FR-06", "Vòng đời Tin đăng\n(Sold / Rented Lifecycle)", 
         "Cho phép chủ tin đăng đánh dấu 'Đã bán' (Sold) hoặc 'Đã cho thuê' (Rented) khi hoàn tất giao dịch. Tin Sold/Rented tự động ẩn khỏi kết quả tìm kiếm công khai nhưng vẫn hiển thị trong tab lịch sử hồ sơ của chủ tin. Cơ chế Auto-closure: Khi tin Bán chuyển sang Sold, hệ thống tự động đóng (Closed) tin Cho thuê có cùng PropertyFingerprint.", "Seller, Landlord, Agent"),
        
        ("FR-07", "Gói Dịch Vụ & Đẩy VIP\n(VIP & Pushes Quota)", 
         "Chức năng 'Đẩy tin VIP': trừ 1 lượt đẩy tin (RemainingPushes), cập nhật IsVip = 1 và gia hạn PriorityTime thêm 7 ngày (hoặc 14/30 ngày tùy gói). Tin VIP có PriorityTime trong tương lai luôn được sắp xếp lên đầu trang tìm kiếm. Kiểm soát chặt: chặn nút đẩy khi RemainingPushes = 0 và điều hướng sang trang Mua gói hội viên.", "Seller, Landlord, Agent"),
        
        ("FR-08", "Quản lý Khách hàng\n(CRM Leads)", 
         "Khách mua/thuê gửi yêu cầu tư vấn và đặt lịch hẹn xem nhà thực tế (gồm Họ tên, SĐT, Email, Ngày xem, Ghi chú). Hệ thống tự động đẩy Lead về bảng điều khiển CRM của chủ tin đăng. Chủ tin cập nhật trạng thái Lead (NEW, CONSULTING, VIEWING, NEGOTIATING, DEALT, CANCELED) và gửi phản hồi cho khách hàng.", "Buyer, Tenant, Seller, Landlord, Agent"),
        
        ("FR-09", "Báo cáo Vi phạm\n(Violation Reports)", 
         "Khách hàng gửi báo cáo vi phạm đối với tin đăng sai sự thật, giá ảo, lừa đảo hoặc hình ảnh phản cảm. Báo cáo chuyển vào hàng đợi xử lý của Quản trị viên (Pending, Resolved, Dismissed).", "All Users, Admin"),
        
        ("FR-10", "Quản trị Toàn diện\n(Admin Management)", 
         "Bảng điều khiển Admin với 5 tab chức năng: (1) Quản lý & duyệt tin đăng BĐS; (2) Thẩm định hồ sơ KYC 3 trạng thái; (3) Quản lý người dùng & Khóa/Mở khóa tài khoản (IsActive); (4) Xử lý báo cáo vi phạm; (5) Thống kê tổng quan sàn.", "Admin")
    ]
    for i, row in enumerate(fr_data):
        for j, val in enumerate(row):
            fr_table.cell(i+1, j).text = val
    style_table(fr_table, [Inches(0.9), Inches(1.5), Inches(3.6), Inches(1.0)])

    add_h2("1.3. Bảng Yêu Cầu Phi Chức Năng (Non-Functional Requirements - NFR)")
    
    nfr_table = doc.add_table(rows=6, cols=3)
    nfr_headers = ["Mã NFR", "Tiêu chuẩn kỹ thuật", "Mô tả triển khai & Chỉ số định lượng"]
    for j, h in enumerate(nfr_headers):
        nfr_table.cell(0, j).text = h
    
    nfr_data = [
        ("NFR-01", "Hiệu năng & Phân trang\n(Performance)", 
         "Thời gian phản hồi API trung bình < 300ms với tải 100 người dùng đồng thời. Phân trang dữ liệu tại tầng Database (EF Core Skip/Take kết hợp OFFSET...FETCH của SQL Server), giới hạn mỗi trang 9-12 tin đăng, tối ưu hóa thời gian tải trang ban đầu < 1.5 giây."),
        
        ("NFR-02", "Bảo mật & Ủy quyền\n(Security & Auth)", 
         "Xác thực chuẩn JWT Bearer Token, chữ ký HMAC-SHA256 bí mật. Mật khẩu người dùng được băm một chiều an toàn bằng BCrypt (Salted Hash). Tầng API kiểm soát phân quyền chặt chẽ thông qua các Policy và Attributes: [Authorize], [Authorize(Roles = 'Admin')], kiểm tra quyền sở hữu bản ghi (OwnerId) trước khi sửa/xóa."),
        
        ("NFR-03", "Chống thao túng & Toàn vẹn\n(Integrity & Anti-abuse)", 
         "Chống thao túng lượt xem ảo (ViewCount): Sử dụng sessionStorage tại Client kết hợp endpoint POST /api/listings/{id}/view, chỉ tăng 1 view duy nhất trong một phiên duyệt tin. Chống trùng lặp tin rác bằng Unique SHA-256 Fingerprint. Đảm bảo toàn vẹn dữ liệu giao dịch ACID khi thực hiện trừ lượt đẩy tin và đóng tin liên đới."),
        
        ("NFR-04", "Tính khả dụng & Trải nghiệm\n(Usability & UI/UX)", 
         "Giao diện chuẩn Responsive tương thích 100% trên cả Desktop, Tablet và Mobile. Hiển thị tiếng Việt có dấu chuẩn Unicode UTF-8 toàn hệ thống. Thiết kế Empty States chuẩn mực khi không có dữ liệu (ảnh minh họa, thông báo thân thiện và nút hành động Call-To-Action)."),
        
        ("NFR-05", "Khả năng bảo trì & Cấu hình\n(Maintainability)", 
         "Kiến trúc phân tầng rõ ràng (Controllers -> Services -> Data Repositories -> Models/DTOs). Cơ chế tự động nhận diện SQL Server Instance (ResolveSqlConnectionString) hỗ trợ cài đặt và chạy ngay trên máy chấm bài của giảng viên mà không cần sửa chuỗi kết nối thủ công. Hàm EnsureDatabaseSchemaUpdatedAsync tự động cập nhật cấu trúc bảng khi có thay đổi.")
    ]
    for i, row in enumerate(nfr_data):
        for j, val in enumerate(row):
            nfr_table.cell(i+1, j).text = val
    style_table(nfr_table, [Inches(1.0), Inches(2.0), Inches(4.0)])

    doc.add_page_break()

    # =========================================================================
    # PHẦN 2: HỆ THỐNG SƠ ĐỒ PHÂN TÍCH & THIẾT KẾ (UML & DFD)
    # =========================================================================
    add_h1("PHẦN 2: HỆ THỐNG SƠ ĐỒ PHÂN TÍCH & THIẾT KẾ (UML & DFD)")

    add_h2("2.1. Hệ Thống Sơ Đồ Use Case")
    add_body("Sơ đồ Use Case tổng quát mô tả sự tương tác giữa 4 tác nhân (Guest, Buyer/Tenant, Seller/Landlord/Agent, Admin) với 15 ca sử dụng cốt lõi của hệ thống:")

    add_callout_box(
        doc,
        "ĐẶC TẢ SƠ ĐỒ USE CASE TỔNG QUÁT (15 USE CASES)",
        [
            "[Actor: Guest] ----> (UC-01: Đăng ký / Đăng nhập tài khoản)",
            "[Actor: Guest] ----> (UC-02: Tìm kiếm & Lọc BĐS đa tiêu chí)",
            "[Actor: Guest] ----> (UC-03: Xem chi tiết tin đăng & BĐS tương tự)",
            "",
            "[Actor: Buyer/Tenant] --(kế thừa Guest)--> (UC-04: Quản lý tin lưu yêu thích)",
            "[Actor: Buyer/Tenant] ----> (UC-05: Đặt lịch hẹn xem nhà / Tư vấn BĐS - Lead)",
            "[Actor: Buyer/Tenant] ----> (UC-06: Xem phản hồi lịch hẹn từ chủ nhà)",
            "[Actor: Buyer/Tenant] ----> (UC-07: Nộp hồ sơ xác minh KYC nâng quyền đăng tin)",
            "[Actor: Buyer/Tenant] ----> (UC-08: Gửi báo cáo vi phạm tin đăng)",
            "",
            "[Actor: Seller/Landlord/Agent] --(kế thừa Buyer)--> (UC-09: Đăng tin BĐS Mua bán & Cho thuê)",
            "[Actor: Seller/Landlord/Agent] ----> (UC-10: Quản lý tin đăng: Sửa, Xóa, Ẩn tin)",
            "[Actor: Seller/Landlord/Agent] ----> (UC-11: Đóng giao dịch: Đánh dấu Đã bán / Đã cho thuê)",
            "[Actor: Seller/Landlord/Agent] ----> (UC-12: Đẩy tin VIP ưu tiên & Mua gói dịch vụ)",
            "[Actor: Seller/Landlord/Agent] ----> (UC-13: Quản lý khách hàng CRM Leads & Gửi phản hồi)",
            "",
            "[Actor: Admin] ----> (UC-14: Kiểm duyệt tin đăng & Xử lý báo cáo vi phạm)",
            "[Actor: Admin] ----> (UC-15: Thẩm định hồ sơ KYC & Quản trị người dùng toàn sàn)"
        ]
    )

    add_h3("Bảng Đặc Tả Chi Tiết 4 Use Case Cốt Lõi (Use Case Specifications)")
    
    uc_spec_table = doc.add_table(rows=5, cols=4)
    uc_spec_headers = ["Mã UC / Tên", "Tiền điều kiện (Preconditions)", "Luồng chính (Main Flow)", "Hậu điều kiện / Luồng ngoại lệ"]
    for j, h in enumerate(uc_spec_headers):
        uc_spec_table.cell(0, j).text = h
        
    uc_spec_data = [
        ("UC-09: Đăng tin BĐS & Check trùng lặp", 
         "Người dùng đã đăng nhập, vai trò có quyền đăng tin (Seller/Landlord/Agent), tài khoản đã xác minh KYC (IsVerified = true).", 
         "1. Người dùng chọn tab Bán hoặc Cho thuê.\n2. Nhập thông tin bắt buộc: Tiêu đề, Giá, Diện tích, Địa chỉ, Thành phố, Quận, Ảnh.\n3. Nhấn nút Submit.\n4. Hệ thống chuẩn hóa chuỗi và tính PropertyFingerprint = SHA256(...).\n5. Kiểm tra DB xem cùng chủ tin đã có tin nào trùng fingerprint và cùng loại giao dịch chưa.\n6. Nếu chưa, lưu tin trạng thái Pending/Approved và trả về mã 201 Created.", 
         "- Thành công: Tin đăng được tạo, gắn fingerprint, hiển thị trong danh sách.\n- Ngoại lệ (409 Conflict): Thông báo lỗi 'BĐS này bạn đã đăng tin trước đó' và chặn lưu."),
         
        ("UC-07/15: Thẩm định hồ sơ KYC 2 lớp", 
         "Người mua/thuê có nhu cầu nâng quyền, đã xác thực Số điện thoại (PhoneVerified = true).", 
         "1. Người dùng upload 2 mặt CCCD, số CCCD, Mã số thuế, Chứng chỉ môi giới (nếu là Agent) -> Trạng thái KycStatus = Pending.\n2. Admin đăng nhập vào trang Quản lý KYC (admin.html -> Tab KYC).\n3. Admin xem chi tiết ảnh chụp CCCD, thông tin đối soát.\n4. Admin nhấn nút 'Phê duyệt' hoặc 'Từ chối' (nhập lý do từ chối).", 
         "- Phê duyệt: Cập nhật KycStatus = Approved, IsVerified = true, cấp quyền Role mới (Seller/Landlord/Agent).\n- Từ chối: KycStatus = Rejected, lưu KycRejectReason; hiển thị hộp cảnh báo tại Profile người dùng kèm nút Nộp lại."),
         
        ("UC-12: Đẩy tin VIP ưu tiên hiển thị", 
         "Người dùng là chủ sở hữu tin đăng (OwnerId trùng khớp), tin đang ở trạng thái 'Approved', chưa bị đóng.", 
         "1. Tại trang Quản lý tin đăng cá nhân, người dùng nhấn nút '⭐ Đẩy tin VIP'.\n2. Hệ thống kiểm tra số lượt RemainingPushes của người dùng trong DB.\n3. Nếu RemainingPushes > 0: Trừ 1 lượt, gán IsVip = true, gia hạn PriorityTime = GETDATE() + 7 ngày.\n4. Ghi nhận giao dịch thành công và cập nhật lại giao diện ngay lập tức.", 
         "- Thành công: Tin đăng được đưa lên nhóm ưu tiên đầu bảng tìm kiếm.\n- Ngoại lệ (Hết lượt): RemainingPushes = 0, hệ thống vô hiệu hóa nút đẩy và hiển thị thông báo chuyển hướng sang trang Mua gói dịch vụ."),
         
        ("UC-05/13: Đặt lịch xem nhà & CRM Leads", 
         "Khách hàng đã đăng nhập tài khoản Buyer/Tenant, xem một tin đăng BĐS cụ thể.", 
         "1. Người mua nhấn nút 'Đặt lịch hẹn xem nhà / Tư vấn' tại trang chi tiết tin.\n2. Nhập ngày hẹn mong muốn (ViewingDate), ghi chú nhu cầu.\n3. Nhấn Gửi -> Hệ thống tạo bản ghi Lead mới trạng thái NEW.\n4. Chủ nhà đăng nhập vào Hồ sơ cá nhân -> Tab 'Quản lý khách hàng (CRM Mini)'.\n5. Chủ nhà xem danh sách khách, chọn trạng thái (VIEWING) và nhập nội dung phản hồi.\n6. Khách hàng vào Tab 'Lịch hẹn xem BĐS' xem tin nhắn phản hồi của chủ nhà.", 
         "- Thành công: Thông tin tương tác hai chiều được lưu vết đầy đủ trong bảng Leads (RespondedAt, ResponseMessage), hỗ trợ chốt giao dịch.")
    ]
    for i, row in enumerate(uc_spec_data):
        for j, val in enumerate(row):
            uc_spec_table.cell(i+1, j).text = val
    style_table(uc_spec_table, [Inches(1.2), Inches(1.8), Inches(2.2), Inches(1.8)])

    add_h2("2.2. Hệ Thống Sơ Đồ Hoạt Động (Activity Diagrams - AD)")
    add_body("Hệ thống sơ đồ hoạt động mô tả tiến trình luồng điều khiển nghiệp vụ chi tiết của 3 nghiệp vụ trọng tâm:")

    add_callout_box(
        doc,
        "AD-01: QUY TRÌNH ĐĂNG TIN BĐS & KIỂM TRA TRÙNG LẶP PROPERTYFINGERPRINT",
        [
            "(*) Bắt đầu",
            "  │",
            "  ▼",
            "[Người dùng mở Form Đăng tin BĐS (Bán hoặc Cho thuê)]",
            "  │",
            "  ▼",
            "<Kiểm tra trạng thái KYC của User?>",
            "  ├── [Chưa KYC / Bị từ chối] ──> [Hiển thị yêu cầu xác minh KYC] ──> (*) Kết thúc",
            "  │",
            "  └── [Đã duyệt KYC (Approved)]",
            "        │",
            "        ▼",
            "      [Người dùng điền Form: Title, Price, Area, Address, City, District, Images]",
            "        │",
            "        ▼",
            "      <Validation hợp lệ phía Client?>",
            "        ├── [Sai/Thiếu trường] ──> [Báo lỗi đỏ trường bắt buộc] ──> (Quay lại Form)",
            "        │",
            "        └── [Hợp lệ] ──> [Gửi request POST /api/listings]",
            "              │",
            "              ▼",
            "            [Backend tính PropertyFingerprint = SHA256(City, District, Address, Area, Beds)]",
            "              │",
            "              ▼",
            "            <Query DB: Đã tồn tại tin cùng OwnerId + Type + Fingerprint (Approved/Pending)?>",
            "              ├── [Đã tồn tại] ──> [Trả về HTTP 409 Conflict 'BĐS này bạn đã đăng tin'] ──> (*) Dừng",
            "              │",
            "              └── [Chưa tồn tại]",
            "                    │",
            "                    ▼",
            "                  [Lưu tin vào Database (Status = Approved/Pending, gắn Fingerprint)]",
            "                    │",
            "                    ▼",
            "                  [Trả về HTTP 201 Created] ──> [Chuyển hướng đến tin chi tiết] ──> (*) Kết thúc"
        ]
    )

    add_callout_box(
        doc,
        "AD-02: QUY TRÌNH XÁC MINH DANH TÍNH KYC 2 LỚP",
        [
            "(*) Bắt đầu",
            "  │",
            "  ▼",
            "[Người dùng chọn Vai trò muốn nâng cấp: Seller / Landlord / Agent]",
            "  │",
            "  ▼",
            "<Số điện thoại đã xác thực (PhoneVerified)?>",
            "  ├── [Chưa xác thực] ──> [Nhập OTP gửi về SĐT để xác thực lớp 1]",
            "  │",
            "  └── [Đã xác thực]",
            "        │",
            "        ▼",
            "      [Người dùng upload 2 mặt CCCD, Mã số thuế, Chứng chỉ môi giới]",
            "        │",
            "        ▼",
            "      [Gửi request POST /api/kyc/submit -> KycRequests.Status = 'PENDING']",
            "        │",
            "        ▼",
            "      [Admin đăng nhập hệ thống, mở Tab Thẩm định KYC]",
            "        │",
            "        ▼",
            "      [Admin kiểm tra tính hợp lệ của ảnh CCCD và đối soát thông tin]",
            "        │",
            "        ▼",
            "      <Quyết định của Admin?>",
            "        ├── [Từ chối (Reject)] ──> [Nhập lý do từ chối] ──> [KycStatus = 'Rejected']",
            "        │                             │",
            "        │                             ▼",
            "        │                         [User nhận thông báo lỗi tại Profile & Nộp lại hồ sơ] ──> (*)",
            "        │",
            "        └── [Phê duyệt (Approve)]",
            "              │",
            "              ▼",
            "            [Cập nhật KycStatus = 'Approved', IsVerified = true, cấp Role mới]",
            "              │",
            "              ▼",
            "            [User nhận tích xanh KYC, mở khóa tính năng Đăng tin BĐS] ──> (*) Kết thúc"
        ]
    )

    add_callout_box(
        doc,
        "AD-03: QUY TRÌNH ĐẨY TIN VIP & TRỪ LƯỢT REMAININGPUSHES",
        [
            "(*) Bắt đầu ──> [User mở trang 'Quản lý tin đăng của tôi']",
            "  │",
            "  ▼",
            "[User bấm nút '⭐ Đẩy tin VIP' trên một tin đăng đang Approved]",
            "  │",
            "  ▼",
            "[Backend truy vấn bảng Users lấy RemainingPushes]",
            "  │",
            "  ▼",
            "<RemainingPushes > 0?>",
            "  ├── [Bằng 0 (Hết lượt)]",
            "  │     │",
            "  │     ▼",
            "  │   [Thông báo: 'Bạn đã dùng hết lượt đẩy tin VIP']",
            "  │   [Hiển thị nút điều hướng: 'Mua thêm gói dịch vụ & Lượt đẩy tin' -> packages.html] ──> (*)",
            "  │",
            "  └── [Lớn hơn 0 (Còn lượt)]",
            "        │",
            "        ▼",
            "      [Bắt đầu Database Transaction]",
            "      ├── [Giảm: Users.RemainingPushes = Users.RemainingPushes - 1]",
            "      └── [Cập nhật: Listings.IsVip = 1, PriorityTime = DATEADD(DAY, 7, GETDATE())]",
            "      [Commit Transaction]",
            "        │",
            "        ▼",
            "      [Tin đăng lập tức nhảy lên vị trí ưu tiên đầu trang tìm kiếm công khai] ──> (*) Kết thúc"
        ]
    )

    add_h2("2.3. Hệ Thống Sơ Đồ Tuần Tự (Sequence Diagrams - SD)")
    add_body("Sơ đồ tuần tự thể hiện các bước truyền thông điệp theo thời gian giữa các đối tượng (Client UI -> Controller -> DbContext -> SQL Server):")

    add_callout_box(
        doc,
        "SD-01: LUỒNG ĐĂNG TIN & CHECK TRÙNG LẶP SHA-256 (409 CONFLICT VS 201 CREATED)",
        [
            "Client (Browser)         ListingsController            AppDbContext / SQL Server",
            "      │                            │                               │",
            "      │── 1. POST /api/listings ──>│                               │",
            "      │   (Title, Address, Price..)│                               │",
            "      │                            │── 2. Check JWT & Role ───────>│",
            "      │                            │<── Trả về User info (KYC) ────│",
            "      │                            │                               │",
            "      │                            │[3. Tính PropertyFingerprint   │",
            "      │                            │ = SHA256(City+District+...)]  │",
            "      │                            │                               │",
            "      │                            │── 4. Query Check Duplicate ──>│",
            "      │                            │   WHERE OwnerId=X AND Type=Y  │",
            "      │                            │   AND Fingerprint=FP          │",
            "      │                            │<── Kết quả tìm kiếm ──────────│",
            "      │                            │                               │",
            "      │                            │<ALT: Nếu ĐÃ TỒN TẠI>          │",
            "      │<── 5a. HTTP 409 Conflict ──│                               │",
            "      │    'BĐS này bạn đã đăng'   │                               │",
            "      │                            │                               │",
            "      │                            │<ALT: Nếu CHƯA TỒN TẠI>        │",
            "      │                            │── 5b. INSERT INTO Listings ──>│",
            "      │                            │<── 6. SaveChangesAsync() OK ──│",
            "      │<── 7. HTTP 201 Created ────│                               │",
            "      │    (Trả về Listing object) │                               │"
        ]
    )

    add_callout_box(
        doc,
        "SD-02: LUỒNG CRM KHÁCH HÀNG TIỀM NĂNG (ĐẶT LỊCH HẸN & PHẢN HỒI)",
        [
            "Người Mua (Buyer)        Người Bán (Seller)        LeadsController        Database (Leads)",
            "      │                         │                         │                      │",
            "      │── 1. POST /api/leads ───┼────────────────────────>│                      │",
            "      │   (ListingId, Date, Note)                         │── 2. INSERT Lead ───>│",
            "      │<── HTTP 201 'Đã gửi' ───┼─────────────────────────│<── Lead Id (NEW) ────│",
            "      │                         │                         │                      │",
            "      │                         │── 3. GET /api/leads ───>│                      │",
            "      │                         │<── Trả về danh sách Lead│<── SELECT Leads ─────│",
            "      │                         │                         │                      │",
            "      │                         │── 4. PUT /api/leads/id ─>│                      │",
            "      │                         │   (Status=VIEWING, Note)│── 5. UPDATE Lead ───>│",
            "      │                         │<── 200 OK 'Đã gửi hẹn' ─│<── RespondedAt ──────│",
            "      │                         │                         │                      │",
            "      │── 6. GET /api/leads/my ─┼────────────────────────>│                      │",
            "      │<── Nhận phản hồi lịch ──┼─────────────────────────│<── SELECT my Leads ──│"
        ]
    )

    add_callout_box(
        doc,
        "SD-03: LUỒNG ADMIN THẨM ĐỊNH KYC & CẤP QUYỀN MỚI",
        [
            "Admin Client                 KycController                AppDbContext / Database",
            "     │                             │                                 │",
            "     │── 1. GET /api/kyc/requests ─>│                                 │",
            "     │   (tab = 'PENDING')         │── 2. Query KycRequests ────────>│",
            "     │<── 3. Trả về ds chờ duyệt ──│<── SELECT * WHERE Status=PENDING│",
            "     │                             │                                 │",
            "     │── 4. PUT /api/kyc/{id}/review                             │",
            "     │   { Action: 'APPROVE' } ───>│                                 │",
            "     │                             │── 5. UPDATE KycRequests ────────>│",
            "     │                             │   SET Status = 'APPROVED'       │",
            "     │                             │                                 │",
            "     │                             │── 6. UPDATE Users ──────────────>│",
            "     │                             │   SET KycStatus='Approved',     │",
            "     │                             │       IsVerified=1, Role=Target │",
            "     │                             │<── 7. SaveChangesAsync() Success│",
            "     │<── 8. HTTP 200 OK ──────────│                                 │",
            "     │   'Phê duyệt thành công!'   │                                 │"
        ]
    )

    add_h2("2.4. Sơ Đồ Lớp (Class Diagram)")
    add_body("Mô hình thực thể bao gồm 5 lớp nghiệp vụ cốt lõi, quan hệ liên kết và các phương thức thực thi:")

    add_callout_box(
        doc,
        "MÔ HÌNH LỚP THỰC THỂ HỆ THỐNG (CLASS DIAGRAM)",
        [
            "┌────────────────────────────────────┐         ┌──────────────────────────────────────┐",
            "│              User                  │ 1     n │               Listing                │",
            "├────────────────────────────────────┼─────────┼──────────────────────────────────────┤",
            "│ + Id: int [PK]                     │         │ + Id: int [PK]                       │",
            "│ + Email: string                    │         │ + Title: string                      │",
            "│ + PasswordHash: string             │         │ + Description: string                │",
            "│ + FullName: string                 │         │ + Type: PropertyType [Sale, Rent]    │",
            "│ + AvatarUrl: string?               │         │ + Price: decimal                     │",
            "│ + Role: Role [Bitmask Enum]        │         │ + Area: double?                      │",
            "│ + IsActive: bool                   │         │ + Address, City, District: string    │",
            "│ + RemainingPushes: int             │         │ + Direction: string?                 │",
            "│ + CurrentPackage: string?          │         │ + Status: ListingStatus              │",
            "│ + IsVerified: bool                 │         │ + ViewCount: int?                    │",
            "│ + KycStatus: string                │         │ + IsVip: bool?                       │",
            "│ + Phone: string?                   │         │ + PriorityTime: DateTime?            │",
            "│ + PhoneVerified: bool              │         │ + PropertyFingerprint: string? [64]  │",
            "│ + TaxCode, TaxType: string?        │         │ + OwnerId: int [FK -> User.Id]       │",
            "├────────────────────────────────────┤         ├──────────────────────────────────────┤",
            "│ + Authenticate(): bool             │         │ + CalculateFingerprint(): string     │",
            "│ + DeductPushQuota(): bool          │         │ + MarkAsSold(): void                 │",
            "│ + UpgradeRole(newRole): void       │         │ + MarkAsRented(): void               │",
            "└─────────────────┬──────────────────┘         └──────────────────┬───────────────────┘",
            "                  │ 1                                             │ 1",
            "                  │                                               │",
            "                  │ n                                             │ n",
            "        ┌─────────┴─────────┐                           ┌─────────┴──────────┐",
            "        │    KycRequest     │                           │        Lead        │",
            "        ├───────────────────┤                           ├────────────────────┤",
            "        │ + Id: int [PK]    │                           │ + Id: int [PK]     │",
            "        │ + UserId: int [FK]│                           │ + ListingId: int   │",
            "        │ + IdCardNumber    │                           │ + OwnerId: int [FK]│",
            "        │ + IdCardFront/Back│                           │ + CustomerName     │",
            "        │ + TaxCode, TaxType│                           │ + CustomerPhone    │",
            "        │ + RequestedRole   │                           │ + Status:LeadStatus│",
            "        │ + Status: string  │                           │ + ResponseMessage  │",
            "        │ + RejectReason    │                           │ + ViewingDate      │",
            "        └───────────────────┘                           └────────────────────┘"
        ]
    )

    add_h2("2.5. Sơ Đồ Luồng Dữ Liệu (Data Flow Diagrams - DFD)")
    add_body("Sơ đồ luồng dữ liệu mô tả sự chuyển dịch của dòng dữ liệu từ mức ngữ cảnh tổng quát đến các phân rã chi tiết:")

    add_callout_box(
        doc,
        "DFD MỨC 0 (SƠ ĐỒ NGỮ CẢNH - CONTEXT DIAGRAM)",
        [
            "              [ Yêu cầu tìm kiếm / Lọc ] ───>",
            "              <─── [ Danh sách tin BĐS đã duyệt ] ───",
            "  (Guest) ────",
            "              [ Thông tin Đăng ký / Đăng nhập ] ───>",
            "              <─── [ JWT Token / Phân quyền ] ───",
            "                                                     ┌────────────────────────────┐",
            "              [ Yêu cầu tư vấn, Lịch hẹn Lead ] ───> │                            │",
            "              <─── [ Phản hồi từ chủ tin đăng ] ──── │                            │",
            " (Buyer/  ────                                       │         HỆ THỐNG           │",
            "  Tenant)     [ Hồ sơ xác minh KYC (CCCD, Thuế) ] ──>│  SÀN BẤT ĐỘNG SẢN (.NET 9) │",
            "              <─── [ Trạng thái duyệt / Tích xanh ] ─│                            │",
            "                                                     │                            │",
            "              [ Tin đăng Bán/Thuê, Lệnh Đẩy VIP ] ──>│                            │",
            "(Seller/ ─────<─── [ Kết quả Check trùng, Thống kê ] ─│                            │",
            " Landlord/    [ Phản hồi khách hàng CRM Leads ] ───> │                            │",
            "  Agent)                                             └──────────────┬─────────────┘",
            "                                                                    │",
            "              [ Lệnh duyệt tin, Duyệt KYC, Khóa tài khoản ] ────────┤",
            "  (Admin) ────<─── [ Báo cáo vi phạm, Danh sách chờ duyệt ] ────────┘"
        ]
    )

    add_callout_box(
        doc,
        "DFD MỨC 1 (PHÂN RÃ 5 TIẾN TRÌNH & 5 KHO DỮ LIỆU)",
        [
            "• Tiến trình 1.0: Quản lý Xác thực & Xác minh KYC (Tương tác Kho D1: Users, D4: KycRequests)",
            "• Tiến trình 2.0: Quản lý Đăng tin BĐS & Đẩy tin VIP (Tương tác Kho D1: Users, D2: Listings)",
            "• Tiến trình 3.0: Tìm kiếm, Lọc & Gợi ý BĐS tương tự (Đọc từ Kho D2: Listings)",
            "• Tiến trình 4.0: Quản lý Khách hàng tiềm năng CRM Leads (Tương tác Kho D2: Listings, D3: Leads)",
            "• Tiến trình 5.0: Kiểm duyệt nội dung & Báo cáo vi phạm (Tương tác Kho D2: Listings, D5: Reports)"
        ]
    )

    add_callout_box(
        doc,
        "DFD MỨC 2: TIẾN TRÌNH 2.0 - QUẢN LÝ TIN ĐĂNG & ĐẨY TIN VIP",
        [
            "  [User Input] ──> (2.1: Nhận & Validate Form Đăng tin)",
            "                         │",
            "                         ▼ (Dữ liệu hợp lệ)",
            "                   (2.2: Tính mã băm SHA-256 PropertyFingerprint)",
            "                         │",
            "                         ▼ (Mã băm định danh)",
            "                   (2.3: Đối soát trùng lặp với Kho D2: Listings)",
            "                         ├── [Trùng] ──> Trả mã lỗi 409 Conflict",
            "                         └── [Không trùng] ──> Ghi vào Kho D2 (Status = Approved)",
            "                         │",
            "  [Lệnh Đẩy VIP] ─> (2.4: Kiểm tra hạn mức RemainingPushes từ Kho D1: Users)",
            "                         ├── [Hết lượt] ──> Chuyển hướng mua gói dịch vụ",
            "                         └── [Còn lượt] ──> Trừ lượt ở D1 & Cập nhật PriorityTime ở D2"
        ]
    )

    doc.add_page_break()

    # =========================================================================
    # PHẦN 3: THIẾT KẾ CƠ SỞ DỮ LIỆU (DATABASE DESIGN)
    # =========================================================================
    add_h1("PHẦN 3: THIẾT KẾ CƠ SỞ DỮ LIỆU (DATABASE DESIGN)")
    
    add_h2("3.1. Sơ Đồ Mối Quan Hệ Thực Thể (ERD)")
    add_body("Cơ sở dữ liệu bao gồm 5 bảng quan hệ được thiết kế chuẩn hóa đạt chuẩn 3NF:")

    add_callout_box(
        doc,
        "SƠ ĐỒ THỰC THỂ QUAN HỆ (ERD)",
        [
            " [Users] (1) ───────────< (n) [Listings] (OwnerId = Users.Id)",
            "    │                             │",
            "    │ (1)                         │ (1)",
            "    │                             │",
            "    ▼ (n)                         ▼ (n)",
            " [KycRequests]                 [Leads] (ListingId = Listings.Id)",
            " (UserId = Users.Id)              │",
            "                                  │ (1)",
            "                                  ▼ (n)",
            "                               [Reports] (ListingId = Listings.Id)"
        ]
    )

    add_h2("3.2. Từ Điển Dữ Liệu Chi Tiết (Data Dictionary)")
    add_body("Bảng từ điển dữ liệu đặc tả toàn bộ các thuộc tính, kiểu dữ liệu, ràng buộc và ý nghĩa nghiệp vụ của 5 bảng:")

    # Bảng 1: USERS
    add_h3("Bảng 1: Users (Quản lý Người dùng & Trạng thái KYC)")
    u_table = doc.add_table(rows=14, cols=5)
    u_headers = ["Tên cột", "Kiểu dữ liệu", "Khóa / Null", "Giá trị mặc định", "Mô tả nghiệp vụ"]
    for j, h in enumerate(u_headers):
        u_table.cell(0, j).text = h
    u_rows = [
        ("Id", "INT", "PK, NOT NULL", "IDENTITY(1,1)", "Khóa chính tự tăng định danh người dùng"),
        ("Email", "NVARCHAR(100)", "UNIQUE, NOT NULL", "None", "Email đăng nhập hệ thống duy nhất"),
        ("PasswordHash", "NVARCHAR(MAX)", "NOT NULL", "None", "Mật khẩu mã hóa BCrypt an toàn"),
        ("FullName", "NVARCHAR(100)", "NOT NULL", "''", "Họ và tên đầy đủ của người dùng"),
        ("AvatarUrl", "NVARCHAR(1000)", "NULL", "NULL", "Đường dẫn ảnh đại diện cá nhân"),
        ("Role", "NVARCHAR(50)", "NOT NULL", "'Buyer'", "Vai trò hệ thống: Buyer, Tenant, Seller, Landlord, Agent, Admin"),
        ("IsActive", "BIT", "NOT NULL", "1", "Trạng thái kích hoạt tài khoản (1: Hoạt động, 0: Bị khóa)"),
        ("RemainingPushes", "INT", "NOT NULL", "5", "Số lượt đẩy tin VIP còn lại của người dùng"),
        ("CurrentPackage", "NVARCHAR(100)", "NULL", "N'Thành viên thường'", "Tên gói hội viên hoặc gói đẩy tin đang sở hữu"),
        ("IsVerified", "BIT", "NOT NULL", "0", "Huy hiệu tích xanh đã xác thực KYC hợp lệ"),
        ("KycStatus", "NVARCHAR(50)", "NOT NULL", "'None'", "Trạng thái KYC: None, Pending, Approved, Rejected"),
        ("Phone", "NVARCHAR(50)", "NULL", "NULL", "Số điện thoại liên hệ chính thức"),
        ("PhoneVerified", "BIT", "NOT NULL", "0", "Trạng thái đã xác thực OTP số điện thoại")
    ]
    for i, r in enumerate(u_rows):
        for j, v in enumerate(r):
            u_table.cell(i+1, j).text = v
    style_table(u_table, [Inches(1.2), Inches(1.1), Inches(1.2), Inches(1.1), Inches(2.2)])

    # Bảng 2: LISTINGS
    add_h3("Bảng 2: Listings (Quản lý Tin đăng Bất động sản)")
    l_table = doc.add_table(rows=15, cols=5)
    for j, h in enumerate(u_headers):
        l_table.cell(0, j).text = h
    l_rows = [
        ("Id", "INT", "PK, NOT NULL", "IDENTITY(1,1)", "Khóa chính tự tăng của tin đăng"),
        ("Title", "NVARCHAR(200)", "NOT NULL", "None", "Tiêu đề tin đăng (10 - 200 ký tự)"),
        ("Description", "NVARCHAR(2000)", "NOT NULL", "''", "Mô tả chi tiết đặc điểm BĐS"),
        ("Type", "NVARCHAR(20)", "NOT NULL", "None", "Loại giao dịch: 'Sale' (Bán) hoặc 'Rent' (Cho thuê)"),
        ("Price", "DECIMAL(18,2)", "NOT NULL", "None", "Mức giá niêm yết (VNĐ bán hoặc VNĐ/tháng thuê)"),
        ("Address", "NVARCHAR(500)", "NOT NULL", "''", "Số nhà, tên đường, dự án chi tiết"),
        ("City", "NVARCHAR(100)", "NOT NULL", "''", "Tỉnh / Thành phố"),
        ("District", "NVARCHAR(100)", "NOT NULL", "''", "Quận / Huyện"),
        ("Area", "FLOAT", "NULL", "0", "Diện tích sử dụng (m2)"),
        ("Bedrooms / Bathrooms", "INT", "NULL", "0", "Số phòng ngủ và số phòng vệ sinh"),
        ("Direction", "NVARCHAR(50)", "NULL", "N'Đông Nam'", "Hướng phong thủy (Đông, Tây, Nam, Bắc...)"),
        ("Status", "NVARCHAR(20)", "NOT NULL", "'Approved'", "Trạng thái: Pending, Approved, Sold, Rented, Closed"),
        ("IsVip / PriorityTime", "BIT / DATETIME2", "NULL", "0 / NULL", "Cờ đánh dấu VIP và thời hạn ưu tiên hiển thị"),
        ("PropertyFingerprint", "NVARCHAR(64)", "NULL", "NULL", "Mã SHA-256 định danh thực thể BĐS vật lý")
    ]
    for i, r in enumerate(l_rows):
        for j, v in enumerate(r):
            l_table.cell(i+1, j).text = v
    style_table(l_table, [Inches(1.2), Inches(1.1), Inches(1.2), Inches(1.1), Inches(2.2)])

    # Bảng 3: LEADS
    add_h3("Bảng 3: Leads (Quản lý Khách hàng Tiềm năng & Lịch hẹn xem nhà)")
    ld_table = doc.add_table(rows=9, cols=5)
    for j, h in enumerate(u_headers):
        ld_table.cell(0, j).text = h
    ld_rows = [
        ("Id", "INT", "PK, NOT NULL", "IDENTITY(1,1)", "Khóa chính tự tăng của Lead"),
        ("ListingId", "INT", "FK, NOT NULL", "None", "Khóa ngoại tham chiếu đến Listings(Id)"),
        ("OwnerId", "INT", "FK, NOT NULL", "None", "Khóa ngoại tham chiếu chủ tin đăng Users(Id)"),
        ("CustomerName", "NVARCHAR(100)", "NOT NULL", "''", "Họ tên khách hàng có nhu cầu"),
        ("CustomerPhone", "NVARCHAR(50)", "NOT NULL", "''", "Số điện thoại của khách để liên hệ"),
        ("CustomerEmail", "NVARCHAR(100)", "NULL", "NULL", "Email khách hàng (nếu có)"),
        ("Status", "NVARCHAR(20)", "NOT NULL", "'NEW'", "Trạng thái CRM: NEW, VIEWING, NEGOTIATING, DEALT..."),
        ("ResponseMessage", "NVARCHAR(500)", "NULL", "NULL", "Tin nhắn phản hồi từ chủ nhà gửi cho khách")
    ]
    for i, r in enumerate(ld_rows):
        for j, v in enumerate(r):
            ld_table.cell(i+1, j).text = v
    style_table(ld_table, [Inches(1.2), Inches(1.1), Inches(1.2), Inches(1.1), Inches(2.2)])

    # Bảng 4 & 5: REPORTS & KYCREQUESTS
    add_h3("Bảng 4 & Bảng 5: Reports (Báo cáo vi phạm) & KycRequests (Hồ sơ thẩm định)")
    rp_table = doc.add_table(rows=7, cols=5)
    for j, h in enumerate(u_headers):
        rp_table.cell(0, j).text = h
    rp_rows = [
        ("Reports.ListingId", "INT", "FK, NOT NULL", "None", "Tin đăng bị báo cáo vi phạm"),
        ("Reports.Reason / Details", "NVARCHAR", "NOT NULL / NULL", "None", "Lý do vi phạm và mô tả chi tiết"),
        ("Reports.Status", "NVARCHAR(50)", "NOT NULL", "'Pending'", "Trạng thái xử lý: Pending, Resolved, Dismissed"),
        ("KycRequests.UserId", "INT", "FK, NOT NULL", "None", "Người dùng nộp hồ sơ KYC Users(Id)"),
        ("KycRequests.IdCardFront/Back", "NVARCHAR(MAX)", "NOT NULL", "''", "Link ảnh chụp 2 mặt giấy tờ CCCD"),
        ("KycRequests.Status / Reject", "NVARCHAR", "NOT NULL / NULL", "'PENDING'", "Trạng thái thẩm định: PENDING, APPROVED, REJECTED")
    ]
    for i, r in enumerate(rp_rows):
        for j, v in enumerate(r):
            rp_table.cell(i+1, j).text = v
    style_table(rp_table, [Inches(1.4), Inches(1.1), Inches(1.2), Inches(1.1), Inches(2.0)])

    doc.add_page_break()

    # =========================================================================
    # PHẦN 4: KỊCH BẢN KIỂM THỬ (TEST PLAN) & HƯỚNG DẪN BẢO VỆ ĐỒ ÁN
    # =========================================================================
    add_h1("PHẦN 4: KỊCH BẢN KIỂM THỬ (TEST PLAN) & HƯỚNG DẪN BẢO VỆ ĐỒ ÁN")
    
    add_h2("4.1. Bảng Dữ Liệu Tài Khoản Mẫu Phục Vụ Kiểm Thử (Seed Data)")
    add_body("Hệ thống đã chuẩn bị sẵn 12 tài khoản kiểm thử đại diện đầy đủ các tình huống biên (Edge cases). Mật khẩu chung: 123456")

    acc_table = doc.add_table(rows=13, cols=5)
    acc_headers = ["Email đăng nhập", "Họ tên người dùng", "Vai trò (Role)", "Trạng thái KYC / SĐT", "Gói & Lượt VIP / Mục đích Test"]
    for j, h in enumerate(acc_headers):
        acc_table.cell(0, j).text = h
        
    acc_data = [
        ("admin@batdongsan.vn", "Quản trị viên Hệ thống", "Admin", "Approved (✓ 0900000000)", "Cao cấp (99 lượt) - Duyệt tin, duyệt KYC 3 tab, khóa user."),
        ("seller@batdongsan.vn", "Nguyễn Văn Bán", "Seller", "Approved (✓ 0912345678)", "Tiêu chuẩn (10 lượt) - Đăng tin Bán, Đẩy VIP, Đánh dấu Đã bán."),
        ("landlord@batdongsan.vn", "Lê Thị Cho Thuê", "Landlord", "Approved (✓ 0987654321)", "Tiêu chuẩn (8 lượt) - Đăng tin Thuê, Đánh dấu Đã cho thuê."),
        ("agent@batdongsan.vn", "Lê Hoàng Môi Giới", "Agent", "Approved (✓ 0909999888)", "Cao cấp (25 lượt) - Đăng cả Bán & Thuê, CRM Leads."),
        ("buyer@batdongsan.vn", "Phạm Khách Mua", "Buyer", "Pending (✓ 0988111222)", "Thường (0 lượt) - Test badge 'Chờ duyệt nâng cấp', đặt lịch xem."),
        ("tenant@batdongsan.vn", "Vũ Khách Thuê Nhà", "Tenant", "None (✓ 0903222333)", "Thường (0 lượt) - Tìm thuê nhà, lưu tin yêu thích, gửi lead."),
        ("kyc_rejected@batdongsan.vn", "Trần Văn Từ Chối", "Buyer", "Rejected (✓ 0912345999)", "Thường (0 lượt) - Test alert hiển thị lý do từ chối & Nộp lại."),
        ("nopush@batdongsan.vn", "Phan Văn Hết Lượt", "Seller", "Approved (✓ 0933888999)", "0 lượt - Test chặn nút đẩy tin VIP & chuyển trang Mua gói."),
        ("owner10@batdongsan.vn", "Vũ Đình Cường", "Seller", "Approved (✓ 0977888999)", "Gói 10 lượt vĩnh viễn - Test tài khoản mua gói VIP lớn."),
        ("weekend@batdongsan.vn", "Phan Văn Nam", "Seller", "Approved (✓ 0966555444)", "Gói Cuối tuần vàng (4 lượt) - Đăng tin biệt thự."),
        ("quick3@batdongsan.vn", "Hoàng Thị Mai", "Seller", "Approved (✓ 0944333222)", "Combo Bán nhanh (3 lượt) - Đăng bán căn hộ cao cấp."),
        ("single@batdongsan.vn", "Đỗ Đức Toàn", "Seller", "Approved (✓ 0933222111)", "Đẩy lẻ (1 lượt) - Test trừ lượt đẩy tin từ 1 về 0.")
    ]
    for i, r in enumerate(acc_data):
        for j, v in enumerate(r):
            acc_table.cell(i+1, j).text = v
    style_table(acc_table, [Inches(1.5), Inches(1.3), Inches(0.8), Inches(1.3), Inches(1.9)])

    add_h2("4.2. Bảng 15 Kịch Bản Kiểm Thử Chi Tiết (Test Cases - TC-01 đến TC-15)")
    add_body("Bảng test case cung cấp từng bước thao tác giao diện và kết quả kỳ vọng cho buổi đánh giá:")

    tc_table = doc.add_table(rows=16, cols=4)
    tc_headers = ["Mã TC / Phân hệ", "Tài khoản test", "Các bước thao tác trên giao diện", "Kết quả kỳ vọng (Expected Result)"]
    for j, h in enumerate(tc_headers):
        tc_table.cell(0, j).text = h
        
    tc_rows = [
        ("TC-01: Đăng nhập & RBAC", "admin@batdongsan.vn", 
         "1. Mở login.html\n2. Nhập email admin, pass 123456\n3. Nhấn Đăng nhập.", 
         "Đăng nhập thành công, lưu JWT vào localStorage. Menu xuất hiện nút 'Quản trị Admin' dẫn sang trang admin.html."),
         
        ("TC-02: Phân quyền Đăng tin", "buyer@batdongsan.vn", 
         "1. Đăng nhập tài khoản Buyer.\n2. Quan sát nút Đăng tin trên Header hoặc bấm thử.", 
         "Nút đăng tin bị ẩn hoặc hiển thị cảnh báo 'Bạn cần xác minh KYC để mở quyền đăng tin BĐS'."),
         
        ("TC-03: Quick Filter Chips", "Khách vãng lai", 
         "1. Mở trang chủ home_property_search.html.\n2. Bấm vào tag 'Hà Nội' hoặc 'Chung cư Hà Nội'.", 
         "Bộ lọc lập tức tự động áp dụng và danh sách BĐS được lọc lại chính xác mà không cần gõ lại ô tìm kiếm."),
         
        ("TC-04: Lọc đa tiêu chí", "Khách vãng lai", 
         "1. Chọn Thành phố: 'Hồ Chí Minh'.\n2. Chọn Giá: '2 - 5 tỷ'.\n3. Chọn Hướng: 'Đông Nam'.", 
         "Hiển thị danh sách kết quả thỏa mãn đồng thời cả 3 điều kiện, phân trang mượt mà."),
         
        ("TC-05: Chống F5 View ảo", "Khách vãng lai", 
         "1. Mở chi tiết 1 tin BĐS (Ghi nhận ViewCount = X).\n2. Nhấn phím F5 tải lại trang 5 lần liên tục.", 
         "sessionStorage ghi nhận tin đã xem. ViewCount vẫn giữ nguyên X+1, không bị tăng ảo."),
         
        ("TC-06: Đề xuất BĐS tương tự", "Khách vãng lai", 
         "1. Cuộn xuống cuối trang chi tiết tin đăng (ví dụ căn hộ 3 tỷ ở Cầu Giấy).", 
         "Mục 'Bất động sản tương tự' hiển thị tối đa 4 thẻ cùng Type, cùng City/District, độ lệch giá & diện tích nhỏ nhất."),
         
        ("TC-07: Đăng tin hợp lệ", "seller@batdongsan.vn", 
         "1. Chọn Tab Bán.\n2. Nhập Title > 10 ký tự, Giá >= 1tr, Area > 0, upload 1 ảnh.\n3. Bấm Đăng tin.", 
         "Hệ thống thông báo 'Đăng tin thành công' (201 Created), tin xuất hiện trong trang quản lý của User."),
         
        ("TC-08: Chống trùng SHA-256", "seller@batdongsan.vn", 
         "1. Nhập lại chính xác địa chỉ và diện tích căn nhà vừa đăng ở TC-07.\n2. Bấm Đăng tin.", 
         "Backend chặn với mã 409 Conflict. Giao diện hiển thị cảnh báo đỏ 'Bất động sản này bạn đã đăng tin trước đó!'."),
         
        ("TC-09: Đánh dấu Đã bán", "seller@batdongsan.vn", 
         "1. Vào user_profile.html -> Tin đăng của tôi.\n2. Tại tin Approved loại Sale, bấm 'Đánh dấu Đã bán'.", 
         "Trạng thái tin đổi sang 'Sold' kèm badge xám. Tin tự động ẩn khỏi trang tìm kiếm công khai."),
         
        ("TC-10: Đóng tin Cho thuê", "seller@batdongsan.vn", 
         "1. Kiểm tra tin Cho thuê (Rent) có cùng địa chỉ (cùng Fingerprint) với tin vừa đánh dấu Đã bán ở TC-09.", 
         "Tin Rent tự động chuyển sang trạng thái 'Closed' (Đã đóng do BĐS đã bán), bảo đảm tính toàn vẹn thị trường."),
         
        ("TC-11: Đẩy tin VIP thành công", "seller@batdongsan.vn", 
         "1. Tại tin Approved, bấm nút '⭐ Đẩy tin VIP' (RemainingPushes đang là 10).", 
         "RemainingPushes giảm còn 9 lượt. Tin đăng được gắn nhãn VIP và đưa lên vị trí đầu tiên của trang tìm kiếm."),
         
        ("TC-12: Chặn đẩy VIP hết lượt", "nopush@batdongsan.vn", 
         "1. Đăng nhập nopush@batdongsan.vn (0 lượt).\n2. Bấm nút Đẩy tin VIP.", 
         "Hệ thống vô hiệu hóa nút đẩy và hiển thị popup: 'Bạn đã hết lượt đẩy tin' kèm link sang packages.html."),
         
        ("TC-13: Đặt lịch xem nhà", "buyer@batdongsan.vn", 
         "1. Vào chi tiết tin của Seller.\n2. Nhập ngày hẹn và ghi chú -> Bấm 'Gửi yêu cầu'.", 
         "Thông báo gửi thành công. Lead xuất hiện trong Tab CRM Khách hàng của chủ tin đăng."),
         
        ("TC-14: Phản hồi CRM Leads", "seller@batdongsan.vn", 
         "1. Mở user_profile.html -> Tab CRM Khách hàng.\n2. Chọn Lead ở TC-13, nhập phản hồi -> Bấm Gửi.", 
         "Khách mua vào Tab 'Lịch hẹn xem BĐS' nhìn thấy ngay câu trả lời của chủ nhà."),
         
        ("TC-15: Admin duyệt KYC", "admin@batdongsan.vn", 
         "1. Mở admin.html -> Tab Quản lý KYC.\n2. Chọn hồ sơ của buyer@batdongsan.vn -> Bấm Phê duyệt.", 
         "Trạng thái chuyển sang APPROVED. Tài khoản buyer@batdongsan.vn được nâng quyền thành Seller, mở khóa đăng tin.")
    ]
    for i, r in enumerate(tc_rows):
        for j, v in enumerate(r):
            tc_table.cell(i+1, j).text = v
    style_table(tc_table, [Inches(1.3), Inches(1.2), Inches(2.2), Inches(2.1)])

    add_h2("4.3. Kịch Bản Demo 5 Phút Khép Kín Dành Cho Buổi Báo Cáo")
    add_body("Quy trình 5 bước liền mạch giúp sinh viên trình bày trọn vẹn sức mạnh của đồ án trước hội đồng chấm thi:")
    add_body("1. Phút 0 - 1: Giới thiệu Trang chủ & Bộ lọc thông minh: Trình diễn thanh tìm kiếm, nhấn các nút Quick Filter Chips và bộ lọc đa tiêu chí; mở 1 tin chi tiết để chỉ ra cơ chế chống tăng ViewCount ảo (F5 không đổi view) và mục 'Bất động sản tương tự'.", bold_prefix="Bước 1: ")
    add_body("2. Phút 1 - 2: Luồng Tương tác CRM Khách hàng (Buyer -> Seller): Dùng tài khoản buyer@batdongsan.vn đặt lịch xem nhà; sau đó đăng nhập seller@batdongsan.vn mở tab CRM Mini, xác nhận lịch hẹn và gửi phản hồi hai chiều.", bold_prefix="Bước 2: ")
    add_body("3. Phút 2 - 3: Luồng Đăng tin & Kiểm tra Thuật toán SHA-256 PropertyFingerprint: Dùng seller@batdongsan.vn đăng một tin mới; tiếp tục bấm đăng lại căn nhà đó để giảng viên thấy hệ thống chặn 409 Conflict chống tin rác tức thì.", bold_prefix="Bước 3: ")
    add_body("4. Phút 3 - 4: Luồng Vòng đời Tin đăng & Đẩy tin VIP: Đánh dấu tin 'Đã bán' (Sold) để thấy tin tự ẩn khỏi tìm kiếm; chuyển sang tài khoản nopush@batdongsan.vn để chứng minh luồng chặn đẩy tin khi hết lượt.", bold_prefix="Bước 4: ")
    add_body("5. Phút 4 - 5: Bảng điều khiển Quản trị viên (Admin): Đăng nhập admin@batdongsan.vn, trình diễn duyệt hồ sơ KYC 3 tab (Pending, Approved, Rejected) và xử lý báo cáo vi phạm nội dung.", bold_prefix="Bước 5: ")

    add_h2("4.4. Bộ 10 Câu Hỏi Vấn Đáp Phản Biện (Q&A) Kèm Đáp Án Chuẩn Điểm 10")
    
    qa_list = [
        ("Câu 1: Thuật toán PropertyFingerprint hoạt động như thế nào và tại sao lại dùng SHA-256?", 
         "Đáp án: Hệ thống chuẩn hóa địa chỉ tiếng Việt qua Unicode FormD (bỏ dấu, loại ký tự lạ, đưa về chữ thường), sau đó ghép chuỗi chuẩn: 'city:hanoi|district:caugiay|address:123xuanthuy|area:75|bed:2'. Dùng hàm băm SHA-256 để tạo mã hash 64 ký tự hex có tính đơn ánh cực cao (xác suất đụng độ ~ 0), kích thước cố định, lập chỉ mục (index) cực nhanh trong SQL Server."),
         
        ("Câu 2: Tại sao PropertyFingerprint không đưa giá (Price) và loại giao dịch (Type) vào chuỗi băm?", 
         "Đáp án: Vì một thực thể bất động sản vật lý (ngôi nhà) là duy nhất. Chủ nhà có thể vừa muốn Bán vừa muốn Cho thuê, hoặc thay đổi mức giá theo thời gian. Không băm Price và Type giúp hệ thống liên kết được cặp tin Bán - Thuê của cùng một căn nhà để tự động đóng (Closed) khi nhà đã bán."),
         
        ("Câu 3: Quy trình xác minh KYC 2 lớp có điểm gì ưu việt hơn các sàn thông thường?", 
         "Đáp án: Lớp 1 xác thực SĐT ngăn chặn bot spam đăng ký hàng loạt. Lớp 2 thẩm định CCCD/Mã số thuế đảm bảo chỉ người có pháp nhân hoặc chính chủ mới có quyền đăng tin. Mô hình trạng thái (Pending -> Approved/Rejected) lưu vết lý do từ chối rõ ràng, bảo vệ uy tín sàn."),
         
        ("Câu 4: Cơ chế Multi-Role trong hệ thống được thiết kế như thế nào?", 
         "Đáp án: Sử dụng Enum [Flags] dạng Bitmask trong C# (Buyer=1, Tenant=2, Seller=4, Landlord=8, Agent=16, Admin=64). Điều này cho phép một tài khoản sở hữu đồng thời nhiều vai trò (ví dụ vừa Mua vừa Bán: 1|4 = 5) mà không cần tạo nhiều tài khoản, tương thích hoàn hảo với JWT Claims."),
         
        ("Câu 5: Làm sao để ngăn chặn tình trạng người dùng bấm F5 liên tục làm tăng ViewCount ảo?", 
         "Đáp án: Tại Frontend, hệ thống sử dụng sessionStorage lưu mảng ID các tin đã xem trong phiên truy cập. Khi mở trang chi tiết, nếu ID đã có trong sessionStorage thì không gọi API tăng view. Tại Backend, endpoint GET chi tiết tách biệt với POST /api/listings/{id}/view để kiểm soát view count."),
         
        ("Câu 6: Thuật toán gợi ý 'Bất động sản tương tự' (Similar Listings) được xếp hạng (ranking) ra sao?", 
         "Đáp án: Ưu tiên cứng: Cùng Type (Sale/Rent) và cùng City. Ưu tiên độ tương đồng: Cùng District, sau đó sắp xếp theo tổng khoảng cách giá trị và diện tích: ABS(Price - current) * W1 + ABS(Area - current) * W2. Đồng thời loại trừ chính tin hiện tại và các tin trùng PropertyFingerprint."),
         
        ("Câu 7: Khi một căn nhà được đánh dấu 'Đã bán' (Sold), hệ thống xử lý các tin liên quan như thế nào?", 
         "Đáp án: Trong Controller, khi Status chuyển sang 'Sold', hệ thống tìm trong DB tất cả các tin khác có cùng PropertyFingerprint đang ở trạng thái 'Rent' hoặc 'Approved' và tự động cập nhật chúng sang trạng thái 'Closed'. Điều này ngăn chặn việc nhà đã bán nhưng vẫn hiển thị cho thuê."),
         
        ("Câu 8: Hệ thống xử lý đồng thời (Concurrency) khi nhiều người cùng bấm Đẩy tin VIP như thế nào?", 
         "Đáp án: Sử dụng Database Transaction (hoặc cơ chế Optimistic Concurrency của EF Core). Câu lệnh UPDATE Users SET RemainingPushes = RemainingPushes - 1 WHERE Id = @Id AND RemainingPushes > 0 đảm bảo số lượt không bao giờ bị âm ngay cả khi có nhiều request đồng thời."),
         
        ("Câu 9: Dự án giải quyết bài toán cài đặt cơ sở dữ liệu trên máy chấm bài của Giảng viên như thế nào?", 
         "Đáp án: Hệ thống xây dựng hàm ResolveSqlConnectionString trong Program.cs tự động ping và nhận diện các instance SQL Server phổ biến (., localhost, SQLEXPRESS, LocalDB). Đồng thời hàm EnsureDatabaseSchemaUpdatedAsync tự động chạy ALTER TABLE bổ sung các cột mới nếu DB đã tồn tại."),
         
        ("Câu 10: Kiến trúc phân tầng của dự án mang lại lợi ích gì cho việc bảo trì và mở rộng sau này?", 
         "Đáp án: Tuân thủ mô hình Clean Architecture: Tách biệt Controllers (tiếp nhận HTTP request), Services (xử lý nghiệp vụ, băm fingerprint), Data/AppDbContext (truy vấn DB qua EF Core), DTOs (chuẩn hóa dữ liệu truyền nhận) và Helpers. Dễ dàng chuyển đổi sang Microservices hoặc tích hợp Mobile App qua RESTful API.")
    ]
    
    for q, a in qa_list:
        add_body(q, bold_prefix="❓ ", italic=False)
        add_body(a, bold_prefix="💡 ", italic=True)
        doc.add_paragraph() # Khoảng cách

    # Lưu tài liệu Word
    doc.save(output_path)
    print(f"Báo cáo Word đã được tạo thành công tại: {output_path}")

if __name__ == "__main__":
    out_file = r"c:\Users\Admin\Downloads\Batdongsancode\BaoCao_ThietKe_HeThong_BatDongSan.docx"
    create_report_document(out_file)
