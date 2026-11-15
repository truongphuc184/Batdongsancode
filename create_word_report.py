import os
import sys
import docx
from docx import Document
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_ALIGN_VERTICAL
from docx.oxml import parse_xml, OxmlElement
from docx.oxml.ns import nsdecls, qn

from build_docx import (
    set_cell_background, set_cell_margins, set_table_borders,
    style_table, add_callout, add_diagram_image,
    add_heading_1, add_heading_2, add_heading_3, add_body_paragraph,
    OUTPUT_DOCX
)

DIAGRAM_DIR = "diagrams_cache"

def img(name):
    return os.path.join(DIAGRAM_DIR, f"{name}.png")

print("Đang khởi tạo tài liệu Word chuyên nghiệp...")
doc = Document()

# Thiết lập lề trang tiêu chuẩn A4 (1 inch = 72pt = 1440 dxa)
for section in doc.sections:
    section.top_margin = Inches(1.0)
    section.bottom_margin = Inches(1.0)
    section.left_margin = Inches(1.0)
    section.right_margin = Inches(1.0)
    section.page_width = Inches(8.27)  # A4 width
    section.page_height = Inches(11.69) # A4 height

# Cấu hình Default Font
style_normal = doc.styles['Normal']
font = style_normal.font
font.name = 'Times New Roman'
font.size = Pt(11)
font.color.rgb = RGBColor(31, 41, 55)

# ==============================================================================
# TRANG BÌA (COVER PAGE)
# ==============================================================================
p_cov_top = doc.add_paragraph()
p_cov_top.paragraph_format.space_before = Pt(36)
p_cov_top.paragraph_format.space_after = Pt(4)
p_cov_top.alignment = WD_ALIGN_PARAGRAPH.CENTER
r = p_cov_top.add_run("BÁO CÁO PHÂN TÍCH & THIẾT KẾ HỆ THỐNG PHẦN MỀM")
r.bold = True
r.font.size = Pt(13)
r.font.color.rgb = RGBColor(100, 116, 139)

p_cov_uni = doc.add_paragraph()
p_cov_uni.paragraph_format.space_before = Pt(0)
p_cov_uni.paragraph_format.space_after = Pt(24)
p_cov_uni.alignment = WD_ALIGN_PARAGRAPH.CENTER
r = p_cov_uni.add_run("HỌC VIỆN CÔNG NGHỆ BƯU CHÍNH VIỄN THÔNG / ĐẠI HỌC BÁCH KHOA")
r.bold = True
r.font.size = Pt(11)
r.font.color.rgb = RGBColor(71, 85, 105)

# Line phân cách
p_line = doc.add_paragraph()
p_line.alignment = WD_ALIGN_PARAGRAPH.CENTER
p_line.paragraph_format.space_after = Pt(36)
r_line = p_line.add_run("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━")
r_line.font.color.rgb = RGBColor(30, 58, 138)

p_cov_title = doc.add_paragraph()
p_cov_title.paragraph_format.space_before = Pt(12)
p_cov_title.paragraph_format.space_after = Pt(8)
p_cov_title.alignment = WD_ALIGN_PARAGRAPH.CENTER
r = p_cov_title.add_run("HỆ THỐNG SÀN GIAO DỊCH BẤT ĐỘNG SẢN TRỰC TUYẾN")
r.bold = True
r.font.size = Pt(22)
r.font.color.rgb = RGBColor(30, 58, 138)

p_cov_sub = doc.add_paragraph()
p_cov_sub.paragraph_format.space_before = Pt(0)
p_cov_sub.paragraph_format.space_after = Pt(28)
p_cov_sub.alignment = WD_ALIGN_PARAGRAPH.CENTER
r = p_cov_sub.add_run("NỀN TẢNG KẾT NỐI BĐS TOÀN DIỆN KÈM ĐỊNH DANH KYC & CRM MINI")
r.bold = True
r.font.size = Pt(13)
r.font.color.rgb = RGBColor(15, 118, 110)

p_cov_desc = doc.add_paragraph()
p_cov_desc.paragraph_format.space_before = Pt(12)
p_cov_desc.paragraph_format.space_after = Pt(64)
p_cov_desc.alignment = WD_ALIGN_PARAGRAPH.CENTER
r = p_cov_desc.add_run("Tài liệu đặc tả kiến trúc phần mềm, biểu đồ Use Case, Hoạt động, Tuần tự, Lớp dữ liệu và Luồng thông tin DFD mức 0 - 1")
r.font.italic = True
r.font.size = Pt(10.5)
r.font.color.rgb = RGBColor(100, 116, 139)

# Bảng metadata bìa
tbl_meta = doc.add_table(rows=6, cols=2)
tbl_meta.alignment = WD_TABLE_ALIGNMENT.CENTER
meta_data = [
    ("Hệ thống phát triển:", "BatDongSan.vn Core Engine 2026"),
    ("Công nghệ nền tảng:", "ASP.NET Core 9.0 Web API, EF Core 9, SQL Server, Vanilla SPA"),
    ("Cơ chế xác thực & bảo mật:", "JWT Bearer Token, BCrypt Hashing, Role-based Gatekeeping"),
    ("Xác minh danh tính:", "E-KYC 3 lớp (SMS OTP, CCCD 2 mặt, Mã số thuế & Chứng chỉ BĐS)"),
    ("Gói dịch vụ & Đẩy tin:", "Combo đẩy tin lẻ chính chủ (1, 3, 4, 10 lượt) & Hội viên tháng (Cơ bản, Tiêu chuẩn, Cao cấp)"),
    ("Thời gian hoàn thiện:", "Tháng 11 / 2026")
]
for idx, (label, val) in enumerate(meta_data):
    tbl_meta.cell(idx, 0).paragraphs[0].add_run(label).bold = True
    tbl_meta.cell(idx, 1).paragraphs[0].add_run(val)
style_table(tbl_meta, [2.4, 4.1], header_bg="1E3A8A", alt_bg="F1F5F9")

doc.add_page_break()

# ==============================================================================
# MỤC LỤC TỔNG QUAN
# ==============================================================================
add_heading_1(doc, "MỤC LỤC TỔNG QUAN NỘI DUNG BÁO CÁO")
toc_items = [
    ("PHẦN 1: TỔNG QUAN HỆ THỐNG VÀ CÁC TÁC NHÂN (ACTORS)", "1.1 Bối cảnh & Mục tiêu bài toán\n1.2 Kiến trúc công nghệ tổng thể\n1.3 Phân tích & Đặc tả các tác nhân (Actors)\n1.4 Ma trận phân quyền nghiệp vụ (Role Matrix)"),
    ("PHẦN 2: THIẾT KẾ USE CASE & BẢNG ĐẶC TẢ CHI TIẾT", "2.1 Sơ đồ Use Case tổng quát toàn hệ thống\n2.2 Sơ đồ Use Case phân rã 4 phân hệ cốt lõi\n2.3 Bảng đặc tả chi tiết 5 Use Case trọng tâm"),
    ("PHẦN 3: SƠ ĐỒ HOẠT ĐỘNG (ACTIVITY DIAGRAMS - AD)", "3.1 AD01: Quy trình Xác minh KYC & Rào chắn Gatekeeping\n3.2 AD02: Quy trình Đăng tin & Kiểm duyệt BĐS\n3.3 AD03: Quy trình Mua gói & Đẩy tin lên đầu trang\n3.4 AD04: Quy trình Khách liên hệ & CRM Mini phản hồi\n3.5 AD05: Quy trình Báo cáo sai phạm tin đăng"),
    ("PHẦN 4: SƠ ĐỒ TUẦN TỰ (SEQUENCE DIAGRAMS - SD)", "4.1 SD01: Xác thực & Cấp phát JWT Bearer Token\n4.2 SD02: Đăng tin BĐS với cơ chế kiểm tra KYC\n4.3 SD03: Nộp hồ sơ KYC & Admin phê duyệt tích xanh\n4.4 SD04: Mua gói dịch vụ & Trừ lượt khi đẩy tin\n4.5 SD05: Tìm kiếm & Lọc BĐS đa tiêu chí\n4.6 SD06: Đặt lịch xem nhà & Chủ nhà gửi phản hồi"),
    ("PHẦN 5: SƠ ĐỒ LỚP (CLASS DIAGRAM) ÁNH XẠ TỪ C# CODE", "5.1 Sơ đồ Class Diagram thực thể dữ liệu (Domain Entities)\n5.2 Sơ đồ Class Diagram tầng ứng dụng (Services & Controllers)\n5.3 Bảng từ điển dữ liệu chi tiết (Data Dictionary)"),
    ("PHẦN 6: SƠ ĐỒ LUỒNG DỮ LIỆU (DATA FLOW DIAGRAMS - DFD)", "6.1 Sơ đồ ngữ cảnh hệ thống (DFD Mức 0)\n6.2 Sơ đồ phân rã chức năng (DFD Mức 1)\n6.3 Bảng mô tả luồng thông tin vào/ra và kho dữ liệu"),
    ("PHẦN 7: TỔNG KẾT & ĐÁNH GIÁ KIẾN TRÚC", "7.1 Đánh giá tính toàn vẹn và giải pháp bảo mật\n7.2 Định hướng mở rộng & Khả năng chịu tải cao")
]

tbl_toc = doc.add_table(rows=len(toc_items) + 1, cols=2)
tbl_toc.cell(0, 0).paragraphs[0].add_run("Chương / Phân hệ nội dung")
tbl_toc.cell(0, 1).paragraphs[0].add_run("Các đề mục chi tiết")
for idx, (ch, desc) in enumerate(toc_items, start=1):
    c0 = tbl_toc.cell(idx, 0)
    c0.paragraphs[0].add_run(ch).bold = True
    c1 = tbl_toc.cell(idx, 1)
    c1.paragraphs[0].add_run(desc)
style_table(tbl_toc, [2.6, 3.9], header_bg="1E3A8A", alt_bg="F8FAFC")

doc.add_page_break()

# ==============================================================================
# PHẦN 1: TỔNG QUAN HỆ THỐNG VÀ CÁC TÁC NHÂN (ACTORS)
# ==============================================================================
add_heading_1(doc, "PHẦN 1: TỔNG QUAN HỆ THỐNG VÀ CÁC TÁC NHÂN (ACTORS)")

add_heading_2(doc, "1.1 Bối cảnh và Mục tiêu bài toán")
add_body_paragraph(doc, 
    "Thị trường bất động sản trực tuyến tại Việt Nam hiện đang đối mặt với nhiều thách thức nghiêm trọng: tình trạng tin ảo, kê khống giá bán, thông tin quy hoạch sai lệch và sự thiếu minh bạch về danh tính người đăng tin. Hệ thống Sàn Giao Dịch Bất Động Sản (BatDongSan.vn) được nghiên cứu và xây dựng nhằm giải quyết triệt để các hạn chế trên, mang lại một nền tảng minh bạch, an toàn và hiệu quả cao cho cả người mua, người bán, người thuê và lực lượng môi giới chuyên nghiệp."
)
add_body_paragraph(doc,
    "Hệ thống thiết lập một chuẩn mực mới thông qua cơ chế Định danh người dùng bắt buộc (E-KYC 3 lớp), phân tách vai trò thông minh giữa người tìm kiếm (Người mua / Người thuê) và người cung cấp (Chủ nhà / Môi giới), kết hợp cùng công cụ CRM Mini tích hợp sẵn giúp quản lý lịch hẹn xem nhà và phản hồi tư vấn xuyên suốt."
)

add_heading_2(doc, "1.2 Kiến trúc công nghệ tổng thể")
add_body_paragraph(doc, "Hệ thống được phát triển theo kiến trúc hướng dịch vụ nhiều tầng (Layered Architecture) chuẩn công nghiệp:")
arch_bullets = [
    ("Backend API (ASP.NET Core 9.0): ", "Cung cấp hệ thống RESTful API hiệu năng cao, tích hợp Dependency Injection, Entity Framework Core 9 (ORM) làm việc với SQL Server, xử lý bất đồng bộ (async/await) đảm bảo khả năng đáp ứng hàng chục nghìn lượt truy vấn đồng thời."),
    ("Cơ sở dữ liệu (Microsoft SQL Server): ", "Lưu trữ dữ liệu quan hệ với cấu trúc bảng chuẩn hóa, bảo đảm tính toàn vẹn (ACID), hỗ trợ khóa ngoại, ràng buộc duy nhất (Unique Index), lưu trữ chuỗi Unicode đa ngôn ngữ chuẩn UTF-8 with BOM."),
    ("Xác thực & Bảo mật (JWT & BCrypt): ", "Cơ chế JSON Web Token (JWT Bearer) phi trạng thái (Stateless), mã hóa mật khẩu một chiều với salt ngẫu nhiên chuẩn BCrypt (Work Factor 11), kiểm tra quyền bằng Policy & Claim-based Authorization."),
    ("Frontend (Single Page Architecture - SPA): ", "Giao diện web hiện đại xây dựng trên nền tảng HTML5, Tailwind CSS, JavaScript ES6+, kết nối API không đồng bộ (Fetch API), tối ưu hóa trải nghiệm người dùng không cần tải lại toàn trang."),
    ("Dịch vụ ngoại vi: ", "Tích hợp cổng thanh toán trực tuyến mô phỏng (VNPay QR, Ví MoMo, Chuyển khoản VietQR) và cổng viễn thông giả lập tạo/xác minh mã OTP SMS.")
]
for b_title, b_desc in arch_bullets:
    add_body_paragraph(doc, b_desc, bold_prefix=b_title, space_after=4)

add_heading_2(doc, "1.3 Phân tích & Đặc tả các tác nhân (Actors)")
add_body_paragraph(doc, "Hệ thống xác định 9 tác nhân tham gia tương tác, bao gồm 7 tác nhân người dùng và 2 tác nhân hệ thống bên ngoài:")

tbl_actors = doc.add_table(rows=10, cols=3)
tbl_actors.cell(0, 0).paragraphs[0].add_run("Tác nhân (Actor)")
tbl_actors.cell(0, 1).paragraphs[0].add_run("Bản chất & Vai trò")
tbl_actors.cell(0, 2).paragraphs[0].add_run("Quyền hạn & Phạm vi tương tác chính")

actor_rows = [
    ("Khách vãng lai\n(Guest)", "Người dùng chưa đăng nhập hệ thống", "Duyệt xem trang chủ, tìm kiếm, lọc tin BĐS theo nhiều tiêu chí, xem chi tiết BĐS, đăng ký và đăng nhập."),
    ("Người mua BĐS\n(Buyer)", "Người dùng có nhu cầu tìm mua nhà đất thực", "Lưu tin BĐS yêu thích, gửi lịch hẹn xem nhà thực tế, gửi yêu cầu tư vấn pháp lý/vay vốn, theo dõi phản hồi từ chủ nhà, báo cáo tin vi phạm."),
    ("Người thuê BĐS\n(Tenant)", "Người dùng có nhu cầu thuê căn hộ/phòng trọ", "Tìm kiếm tin cho thuê, gửi yêu cầu hẹn xem phòng trực tiếp, nhận phản hồi từ chủ nhà cho thuê, lưu tin quan tâm."),
    ("Người bán BĐS\n(Seller / Owner)", "Chủ sở hữu nhà đất có nhu cầu bán", "Xác minh KYC, tạo tin đăng bán BĐS, mua gói đẩy tin lẻ/chính chủ vĩnh viễn, thực hiện đẩy tin top, quản lý khách tiềm năng qua CRM Mini, gửi phản hồi lịch hẹn."),
    ("Người cho thuê\n(Landlord)", "Chủ bất động sản cho thuê", "Xác minh KYC, đăng tin cho thuê căn hộ/nhà xưởng/mặt bằng, đẩy tin, quản lý danh sách khách thuê liên hệ, phản hồi giờ xem nhà."),
    ("Môi giới BĐS\n(Agent / Broker)", "Chuyên viên môi giới hoặc sàn giao dịch", "Khai báo chứng chỉ hành nghề BĐS khi KYC, quản lý giỏ hàng nhiều BĐS, mua gói hội viên tháng (Tiêu chuẩn, Cao cấp), đẩy tin hàng loạt, CRM chăm sóc khách hàng chuyên sâu."),
    ("Quản trị viên\n(Admin)", "Ban quản trị sàn giao dịch", "Kiểm duyệt tin đăng BĐS (Duyệt/Từ chối kèm lý do), thẩm định hồ sơ KYC (CCCD, MST, Chứng chỉ), xử lý báo cáo vi phạm, quản trị doanh thu các gói dịch vụ, xem phân tích thị trường."),
    ("Cổng thanh toán\n(Payment Gateway)", "Hệ thống thanh toán đối tác (VNPay / MoMo / VietQR)", "Tiếp nhận yêu cầu thanh toán gói dịch vụ, xử lý giao dịch điện tử và phản hồi kết quả thành công cho hệ thống."),
    ("Tổng đài SMS OTP\n(SMS Gateway)", "Dịch vụ gửi tin nhắn mã xác thực viễn thông", "Tạo và gửi mã OTP 6 chữ số đến số điện thoại người dùng nhằm xác thực số điện thoại chính chủ khi làm thủ tục KYC.")
]
for idx, (a_name, a_role, a_scope) in enumerate(actor_rows, start=1):
    tbl_actors.cell(idx, 0).paragraphs[0].add_run(a_name).bold = True
    tbl_actors.cell(idx, 1).paragraphs[0].add_run(a_role)
    tbl_actors.cell(idx, 2).paragraphs[0].add_run(a_scope)
style_table(tbl_actors, [1.5, 2.0, 3.0], header_bg="1E3A8A", alt_bg="F8FAFC")

add_heading_2(doc, "1.4 Ma trận phân quyền nghiệp vụ (Role Matrix)")
add_body_paragraph(doc, "Bảng ma trận thể hiện sự phân định ranh giới chức năng rõ ràng giữa các nhóm quyền:")

tbl_matrix = doc.add_table(rows=8, cols=6)
headers = ["Nhóm chức năng nghiệp vụ", "Guest", "Buyer/Tenant", "Seller/Landlord", "Broker/Agent", "Admin"]
for j, h in enumerate(headers):
    tbl_matrix.cell(0, j).paragraphs[0].add_run(h)

matrix_data = [
    ("Tìm kiếm, Lọc BĐS, Xem chi tiết", "✔", "✔", "✔", "✔", "✔"),
    ("Lưu tin yêu thích & Đặt lịch xem nhà", "✖", "✔", "✔", "✔", "✖"),
    ("Nộp hồ sơ định danh KYC (CCCD, SĐT, MST)", "✖", "✖ (Không bắt buộc)", "✔ (Bắt buộc)", "✔ (+ Chứng chỉ)", "✖"),
    ("Tạo tin đăng BĐS mới", "✖", "✖ (Bị chặn 403)", "✔ (Khi đã duyệt KYC)", "✔ (Khi đã duyệt KYC)", "✖ (Chỉ kiểm duyệt)"),
    ("Đẩy tin lên đầu trang (Push Listing)", "✖", "✖", "✔ (Trừ 1 lượt)", "✔ (Hạn mức cao)", "✖"),
    ("Mua gói đẩy lẻ & Gói hội viên tháng", "✖", "✖ (Ẩn hoàn toàn)", "✔ (Gói lẻ/Chính chủ)", "✔ (Gói tháng VIP)", "✖"),
    ("Kiểm duyệt tin, Thẩm định KYC, Báo cáo DT", "✖", "✖", "✖", "✖", "✔ (Toàn quyền)")
]
for i, row in enumerate(matrix_data, start=1):
    for j, val in enumerate(row):
        cell = tbl_matrix.cell(i, j)
        run = cell.paragraphs[0].add_run(val)
        if j == 0:
            run.bold = True
        else:
            cell.paragraphs[0].alignment = WD_ALIGN_PARAGRAPH.CENTER
            if "✔" in val:
                run.font.color.rgb = RGBColor(16, 185, 129) # Green
                run.bold = True
            elif "✖" in val:
                run.font.color.rgb = RGBColor(239, 68, 68) # Red
style_table(tbl_matrix, [2.3, 0.7, 1.2, 1.2, 1.2, 1.1], header_bg="1E3A8A", alt_bg="F8FAFC")

add_callout(doc, 
    "Trong thiết kế của hệ thống, các tài khoản Người mua (Buyer) và Người thuê (Tenant) được ẩn hoàn toàn các nút mua gói đẩy tin, lượt đẩy tin và tab KYC trên giao diện trang cá nhân (user_profile.html). Điều này giúp trải nghiệm của khách mua được tối giản, thanh lịch, tập trung vào việc quản lý tin lưu và theo dõi lịch hẹn phản hồi từ chủ nhà.",
    title="TỐI ƯU HÓA TRẢI NGHIỆM NGƯỜI DÙNG THEO VAI TRÒ"
)

doc.add_page_break()

# ==============================================================================
# PHẦN 2: THIẾT KẾ USE CASE & BẢNG ĐẶC TẢ CHI TIẾT
# ==============================================================================
add_heading_1(doc, "PHẦN 2: THIẾT KẾ USE CASE & BẢNG ĐẶC TẢ CHI TIẾT")

add_heading_2(doc, "2.1 Sơ đồ Use Case tổng quát toàn hệ thống (General Use Case)")
add_body_paragraph(doc, "Sơ đồ tổng quát thể hiện toàn cảnh các tương tác giữa 7 nhóm tác nhân người dùng và 2 tác nhân ngoại vi với 14 Use Case chính của sàn giao dịch:")

add_diagram_image(doc, img("uc_general"), "Hình 2.1: Sơ đồ Use Case tổng quát toàn hệ thống Sàn Giao Dịch BĐS (BatDongSan.vn)", width_inch=6.3)

add_heading_2(doc, "2.2 Sơ đồ Use Case phân rã theo các phân hệ nghiệp vụ")

add_heading_3(doc, "2.2.1 Phân hệ Người mua & Người thuê Bất động sản")
add_body_paragraph(doc, "Phân hệ Người mua/thuê tập trung vào các hành vi tìm kiếm, sàng lọc thông tin đa chiều, bảo vệ quyền lợi thông qua kênh đặt lịch xem nhà trực tiếp và báo cáo vi phạm:")
add_diagram_image(doc, img("uc_buyer_tenant"), "Hình 2.2: Sơ đồ Use Case phân rã phân hệ Người mua & Người thuê BĐS", width_inch=5.8)

add_heading_3(doc, "2.2.2 Phân hệ Người bán & Môi giới Bất động sản")
add_body_paragraph(doc, "Phân hệ Người bán/môi giới cung cấp đầy đủ các công cụ để thương mại hóa bất động sản: đăng tin, đẩy tin top, mua gói dịch vụ và CRM Mini quản lý khách hàng tiềm năng:")
add_diagram_image(doc, img("uc_seller_agent"), "Hình 2.3: Sơ đồ Use Case phân rã phân hệ Người bán & Môi giới BĐS", width_inch=5.8)

add_heading_3(doc, "2.2.3 Phân hệ Xác minh danh tính (KYC) & Rào chắn Gatekeeping")
add_body_paragraph(doc, "Đây là phân hệ bảo mật trọng yếu, hoạt động như một rào chắn bắt buộc đối với mọi tài khoản có ý định tạo tin đăng bán hoặc cho thuê trên sàn:")
add_diagram_image(doc, img("uc_kyc"), "Hình 2.4: Sơ đồ Use Case phân rã phân hệ Xác minh danh tính KYC & Gatekeeping", width_inch=5.8)

add_heading_3(doc, "2.2.4 Phân hệ Cổng Quản Trị Hệ Thống (Admin Portal)")
add_body_paragraph(doc, "Cổng quản trị dành riêng cho Admin với 9 Use Case kiểm soát toàn bộ vòng đời của tin đăng, thẩm định KYC, xử lý khiếu nại và giám sát dòng tiền doanh thu:")
add_diagram_image(doc, img("uc_admin"), "Hình 2.5: Sơ đồ Use Case phân rã phân hệ Cổng Quản Trị Admin", width_inch=5.8)

add_heading_2(doc, "2.3 Bảng đặc tả chi tiết 5 Use Case cốt lõi")

# UC 01
add_heading_3(doc, "2.3.1 Bảng đặc tả UC-01: Đăng tin Bất động sản mới")
uc01_data = [
    ("Mã & Tên Use Case", "UC-01: Đăng tin Bất động sản mới (Create Listing)"),
    ("Tác nhân chính", "Người bán (Seller), Người cho thuê (Landlord), Môi giới (Agent)"),
    ("Điều kiện tiên quyết", "1. Người dùng đã đăng nhập (sở hữu JWT Token hợp lệ).\n2. Tài khoản đã hoàn tất xác minh KYC thành công (IsVerified = true).\n3. Tài khoản còn hạn mức lượt đăng/đẩy tin (RemainingPushes > 0)."),
    ("Điều kiện sau", "Một bản ghi Listing mới được tạo với trạng thái 'Pending', chờ Quản trị viên duyệt."),
    ("Luồng sự kiện chính (Basic Flow)", "1. Người dùng bấm nút 'Đăng tin mới ngay' trên giao diện.\n2. Hệ thống kiểm tra điều kiện KYC & số lượt còn lại.\n3. Hệ thống hiển thị Form đăng tin với đầy đủ trường thông tin.\n4. Người dùng nhập: Tiêu đề, Loại BĐS (Bán/Cho thuê), Khoảng giá, Diện tích, Địa chỉ (Tỉnh/Thành, Quận/Huyện, Số nhà), Số phòng ngủ, Phòng tắm, Hướng nhà và tải lên 3 - 6 hình ảnh thực tế.\n5. Người dùng bấm 'Gửi tin đăng'.\n6. Hệ thống kiểm tra hợp lệ dữ liệu (Validation) và lưu bản ghi vào CSDL với Status = 'Pending'.\n7. Hệ thống thông báo gửi tin thành công và hướng dẫn chờ phê duyệt."),
    ("Luồng sự kiện phụ / Ngoại lệ (Alternative Flow)", "4a. Tài khoản chưa duyệt KYC (IsVerified = false):\n   - Hệ thống chặn lại với HTTP 403 (Code: KYC_REQUIRED).\n   - Hiển thị thông báo yêu cầu xác minh CCCD & OTP trước khi đăng tin.\n4b. Tài khoản hết hạn mức (RemainingPushes <= 0):\n   - Hệ thống báo lỗi HTTP 400 (Code: PUSH_LIMIT_REACHED).\n   - Gợi ý người dùng truy cập trang packages.html để mua thêm gói.\n5a. Thiếu trường bắt buộc hoặc ảnh không đúng định dạng:\n   - Hệ thống bôi đỏ các ô lỗi và yêu cầu người dùng bổ sung."),
    ("Quy tắc nghiệp vụ", "BR-01: Tin đăng mới bắt buộc phải qua khâu kiểm duyệt của Admin trước khi được hiển thị công khai trên sàn tìm kiếm."),
    ("API Endpoint liên quan", "POST /api/listings (Headers: Authorization: Bearer {token})")
]
uc01_table = doc.add_table(rows=len(uc01_data), cols=2)
for idx, (lbl, val) in enumerate(uc01_data):
    uc01_table.cell(idx, 0).paragraphs[0].add_run(lbl).bold = True
    uc01_table.cell(idx, 1).paragraphs[0].add_run(val)
style_table(uc01_table, [2.0, 4.5], header_bg="1E3A8A", alt_bg="F8FAFC")

# UC 02
add_heading_3(doc, "2.3.2 Bảng đặc tả UC-02: Tìm kiếm & Lọc Bất động sản đa tiêu chí")
uc02_data = [
    ("Mã & Tên Use Case", "UC-02: Tìm kiếm & Lọc Bất động sản đa tiêu chí (Search & Filter)"),
    ("Tác nhân chính", "Khách vãng lai (Guest), Người mua (Buyer), Người thuê (Tenant)"),
    ("Điều kiện tiên quyết", "Hệ thống đang hoạt động, có dữ liệu tin đăng đã được duyệt (Status = 'Approved')."),
    ("Điều kiện sau", "Danh sách các bất động sản thỏa mãn điều kiện lọc được hiển thị trực quan."),
    ("Luồng sự kiện chính (Basic Flow)", "1. Người dùng nhập từ khóa tìm kiếm (theo tên dự án, đường phố).\n2. Người dùng chọn các tiêu chí lọc: Nhu cầu (Mua bán / Cho thuê), Loại hình BĐS (Căn hộ, Nhà riêng, Biệt thự, Đất nền, Kho xưởng), Tỉnh/Thành phố, Quận/Huyện, Khoảng giá (min - max), Khoảng diện tích (min - max), Số phòng ngủ, Hướng nhà.\n3. Người dùng bấm nút 'Tìm kiếm' (hoặc hệ thống tự động lọc theo thời gian thực).\n4. Backend tiếp nhận các query parameters, áp dụng IQueryable lọc trong SQL Server.\n5. Hệ thống sắp xếp ưu tiên: Các tin được Đẩy top (PriorityTime mới nhất) và tin VIP lên trước, sau đó sắp xếp theo ngày đăng.\n6. Hệ thống trả về danh sách kết quả kèm số lượng tin tìm thấy."),
    ("Luồng ngoại lệ", "4a. Không tìm thấy bất động sản nào phù hợp: Hệ thống hiển thị thông báo 'Không tìm thấy kết quả phù hợp' và gợi ý mở rộng khoảng giá hoặc khu vực lân cận."),
    ("API Endpoint liên quan", "GET /api/listings?city={city}&district={district}&minPrice={min}&maxPrice={max}&type={type}")
]
uc02_table = doc.add_table(rows=len(uc02_data), cols=2)
for idx, (lbl, val) in enumerate(uc02_data):
    uc02_table.cell(idx, 0).paragraphs[0].add_run(lbl).bold = True
    uc02_table.cell(idx, 1).paragraphs[0].add_run(val)
style_table(uc02_table, [2.0, 4.5], header_bg="1E3A8A", alt_bg="F8FAFC")

# UC 03
add_heading_3(doc, "2.3.3 Bảng đặc tả UC-03: Mua gói dịch vụ & Đẩy tin lên đầu trang")
uc03_data = [
    ("Mã & Tên Use Case", "UC-03: Mua gói dịch vụ & Đẩy tin lên đầu trang (Buy Package & Push Listing)"),
    ("Tác nhân chính", "Người bán (Seller), Người cho thuê (Landlord), Môi giới (Agent)"),
    ("Điều kiện tiên quyết", "Người dùng đã đăng nhập tài khoản có quyền đăng tin."),
    ("Điều kiện sau", "1. Số lượt đẩy tin được cộng vào tài khoản; gói dịch vụ được ghi nhận vào doanh thu.\n2. Bất động sản được cập nhật PriorityTime và nổi bật trên đầu kết quả tìm kiếm."),
    ("Luồng sự kiện chính (Basic Flow)", "1. Người dùng vào trang Bảng giá packages.html, xem 2 nhóm gói:\n   - Gói hội viên tháng: Cơ bản (467.000đ/tháng), Tiêu chuẩn (1.267.000đ/tháng), Cao cấp (2.200.000đ/tháng).\n   - Gói đẩy lẻ chính chủ: 1 lượt (15.000đ), 3 lượt (39.000đ), 4 lượt (49.000đ), 10 lượt vĩnh viễn (99.000đ).\n2. Người dùng chọn gói và chọn cổng thanh toán (VNPay QR / MoMo / Chuyển khoản VietQR).\n3. Hệ thống mô phỏng giao dịch thành công, cộng lượt đẩy (RemainingPushes += X), cập nhật CurrentPackage và ghi vào sổ cái giao dịch Admin.\n4. Người dùng trở về danh sách tin, chọn BĐS và bấm 'Đẩy tin lên đầu trang'.\n5. Hệ thống trừ 1 lượt đẩy tin, cập nhật PriorityTime = thời điểm hiện tại."),
    ("Luồng ngoại lệ", "4a. Người dùng bấm đẩy tin khi RemainingPushes = 0: Hệ thống hiển thị cảnh báo và chuyển hướng sang trang packages.html để nạp thêm lượt."),
    ("Quy tắc nghiệp vụ", "BR-02: Gói đẩy lẻ chính chủ 10 lượt vĩnh viễn (99.000đ) không bị giới hạn thời gian hết hạn, phù hợp cho người ít đăng tin (1-2 lần/năm)."),
    ("API Endpoint liên quan", "POST /api/subscriptions/buy | PUT /api/listings/{id}/push")
]
uc03_table = doc.add_table(rows=len(uc03_data), cols=2)
for idx, (lbl, val) in enumerate(uc03_data):
    uc03_table.cell(idx, 0).paragraphs[0].add_run(lbl).bold = True
    uc03_table.cell(idx, 1).paragraphs[0].add_run(val)
style_table(uc03_table, [2.0, 4.5], header_bg="1E3A8A", alt_bg="F8FAFC")

# UC 04
add_heading_3(doc, "2.3.4 Bảng đặc tả UC-04: Xác minh danh tính KYC")
uc04_data = [
    ("Mã & Tên Use Case", "UC-04: Xác minh danh tính KYC (Identity Verification)"),
    ("Tác nhân chính", "Người dùng (Seller, Landlord, Agent), Quản trị viên (Admin)"),
    ("Điều kiện tiên quyết", "Tài khoản người dùng đang ở trạng thái chưa xác minh (IsVerified = false)."),
    ("Điều kiện sau", "Tài khoản được duyệt xác minh (IsVerified = true), hiển thị huy hiệu Tích xanh chính chủ và mở khóa 100% quyền đăng tin."),
    ("Luồng sự kiện chính (Basic Flow)", "1. Người dùng bấm 'Đăng tin' hoặc chọn tab 'Xác minh KYC' trong hồ sơ cá nhân.\n2. Người dùng nhập số điện thoại -> Hệ thống gửi mã OTP 6 số.\n3. Người dùng nhập đúng mã OTP -> Hệ thống xác nhận PhoneVerified = true.\n4. Người dùng tải lên ảnh chụp 2 mặt CCCD, nhập số CCCD và Mã số thuế (MST).\n5. Nếu là Môi giới (Agent), người dùng bổ sung ảnh Chứng chỉ hành nghề BĐS.\n6. Người dùng bấm 'Nộp hồ sơ KYC' -> Hệ thống chuyển trạng thái sang 'PENDING'.\n7. Admin vào tab 'Xác minh KYC' trên trang Quản trị, kiểm tra ảnh CCCD, đối chiếu khuôn mặt và MST.\n8. Admin bấm 'Phê duyệt hồ sơ' -> Hệ thống cập nhật IsVerified = true, KycStatus = 'Approved'."),
    ("Luồng ngoại lệ", "7a. Hồ sơ mờ, số CCCD sai hoặc phát hiện giả mạo:\n   - Admin bấm 'Từ chối' và nhập rõ lý do vi phạm.\n   - Hệ thống cập nhật KycStatus = 'Rejected', người dùng nhận được lý do và nộp lại."),
    ("API Endpoint liên quan", "POST /api/kyc/send-otp | POST /api/kyc/submit | PUT /api/kyc/{id}/approve | PUT /api/kyc/{id}/reject")
]
uc04_table = doc.add_table(rows=len(uc04_data), cols=2)
for idx, (lbl, val) in enumerate(uc04_data):
    uc04_table.cell(idx, 0).paragraphs[0].add_run(lbl).bold = True
    uc04_table.cell(idx, 1).paragraphs[0].add_run(val)
style_table(uc04_table, [2.0, 4.5], header_bg="1E3A8A", alt_bg="F8FAFC")

# UC 05
add_heading_3(doc, "2.3.5 Bảng đặc tả UC-05: Kiểm duyệt tin đăng & Xử lý báo cáo vi phạm")
uc05_data = [
    ("Mã & Tên Use Case", "UC-05: Kiểm duyệt tin & Xử lý báo cáo vi phạm (Moderation & Reports)"),
    ("Tác nhân chính", "Quản trị viên (Admin)"),
    ("Điều kiện tiên quyết", "Admin đăng nhập bằng tài khoản có vai trò 'Admin' (Role = Role.Admin)."),
    ("Điều kiện sau", "Tin đăng hợp lệ được công khai lên sàn; tin vi phạm bị hạ và gỡ bỏ khỏi tìm kiếm."),
    ("Luồng sự kiện chính (Basic Flow)", "1. Admin đăng nhập trang quản trị admin.html.\n2. Hệ thống tải danh sách tin 'Pending' và báo cáo 'Pending' từ API.\n3. Admin duyệt nội dung tin, kiểm tra hình ảnh và địa chỉ thực tế:\n   - Nếu tin đạt: Bấm 'Duyệt tin' -> Status chuyển sang 'Approved'.\n   - Nếu tin sai phạm: Bấm 'Từ chối' -> Chọn lý do gợi ý nhanh (kê giá, ảnh ảo, sai địa chỉ...) -> Status chuyển sang 'Rejected'.\n4. Tại tab 'Báo cáo vi phạm': Admin xem phản ánh từ người dùng (kèm chứng cứ và SĐT người báo cáo).\n5. Admin xác minh thông tin:\n   - Nếu phản ánh đúng: Admin xử lý hạ tin đăng và đánh dấu báo cáo 'Resolved'.\n   - Nếu phản ánh sai sự thật/spam: Admin đánh dấu báo cáo 'Dismissed'."),
    ("Quy tắc nghiệp vụ", "BR-03: Tất cả hành động phê duyệt hoặc từ chối của Admin đều được ghi nhận vào nhật ký hệ thống kèm thời gian và ID người thực hiện."),
    ("API Endpoint liên quan", "PUT /api/listings/{id}/approve | PUT /api/listings/{id}/reject | PUT /api/reports/{id}/status")
]
uc05_table = doc.add_table(rows=len(uc05_data), cols=2)
for idx, (lbl, val) in enumerate(uc05_data):
    uc05_table.cell(idx, 0).paragraphs[0].add_run(lbl).bold = True
    uc05_table.cell(idx, 1).paragraphs[0].add_run(val)
style_table(uc05_table, [2.0, 4.5], header_bg="1E3A8A", alt_bg="F8FAFC")

doc.add_page_break()

# ==============================================================================
# PHẦN 3: SƠ ĐỒ HOẠT ĐỘNG (ACTIVITY DIAGRAMS - AD)
# ==============================================================================
add_heading_1(doc, "PHẦN 3: SƠ ĐỒ HOẠT ĐỘNG (ACTIVITY DIAGRAMS - AD)")

add_heading_2(doc, "3.1 AD-01: Quy trình Xác minh danh tính KYC & Rào chắn Gatekeeping")
add_body_paragraph(doc, "Sơ đồ hoạt động AD-01 mô tả chi tiết đường đi của luồng nghiệp vụ khi người dùng yêu cầu đăng tin BĐS. Rào chắn Gatekeeping thực hiện kiểm tra quyền 2 lớp: kiểm tra vai trò người dùng và kiểm tra cờ xác thực IsVerified:")
add_diagram_image(doc, img("ad_kyc"), "Hình 3.1: Sơ đồ hoạt động AD-01: Quy trình Xác minh danh tính KYC & Rào chắn Gatekeeping", width_inch=6.1)

add_heading_2(doc, "3.2 AD-02: Quy trình Đăng tin mới & Kiểm duyệt tin đăng")
add_body_paragraph(doc, "Sơ đồ AD-02 mô tả quy trình từ lúc Người đăng tin điền dữ liệu, tải ảnh thực tế lên hệ thống cho đến khi Quản trị viên tiến hành hậu kiểm và xuất bản tin lên sàn:")
add_diagram_image(doc, img("ad_listing"), "Hình 3.2: Sơ đồ hoạt động AD-02: Quy trình Đăng tin mới & Phê duyệt bởi Admin", width_inch=6.0)

add_heading_2(doc, "3.3 AD-03: Quy trình Mua gói đẩy tin & Thực hiện đẩy tin top")
add_body_paragraph(doc, "Sơ đồ AD-03 thể hiện vòng tròn nghiệp vụ giữa quản lý số dư lượt đẩy tin, điều hướng sang trang bảng giá khi hết lượt, xử lý thanh toán và cập nhật thời gian ưu tiên PriorityTime:")
add_diagram_image(doc, img("ad_push_package"), "Hình 3.3: Sơ đồ hoạt động AD-03: Mua gói đẩy tin & Thực hiện đẩy tin lên đầu trang", width_inch=6.0)

add_heading_2(doc, "3.4 AD-04: Quy trình Tiếp nhận khách hàng & CRM Mini phản hồi lịch hẹn")
add_body_paragraph(doc, "Sơ đồ AD-04 mô tả luồng khép kín giữa Người mua/thuê gửi yêu cầu hẹn xem nhà thực tế và Chủ nhà/Môi giới tiếp nhận và phản hồi trực tiếp thông qua module CRM Mini:")
add_diagram_image(doc, img("ad_lead_crm"), "Hình 3.4: Sơ đồ hoạt động AD-04: Tiếp nhận khách hàng & Quản lý lịch hẹn qua CRM Mini", width_inch=6.0)

add_heading_2(doc, "3.5 AD-05: Quy trình Báo cáo vi phạm tin đăng và Admin xử lý")
add_body_paragraph(doc, "Sơ đồ AD-05 mô tả cơ chế giám sát cộng đồng: người dùng phát hiện sai lệch báo cáo vi phạm, hệ thống tiếp nhận và Admin tiến hành thẩm tra, hạ tin nếu có gian lận:")
add_diagram_image(doc, img("ad_report"), "Hình 3.5: Sơ đồ hoạt động AD-05: Báo cáo vi phạm tin đăng & Quy trình xử lý của Admin", width_inch=6.0)

doc.add_page_break()

# ==============================================================================
# PHẦN 4: SƠ ĐỒ TUẦN TỰ (SEQUENCE DIAGRAMS - SD)
# ==============================================================================
add_heading_1(doc, "PHẦN 4: SƠ ĐỒ TUẦN TỰ (SEQUENCE DIAGRAMS - SD)")

add_heading_2(doc, "4.1 SD-01: Xác thực người dùng & Cấp phát JWT Bearer Token")
add_body_paragraph(doc, "Sơ đồ SD-01 thể hiện luồng giao tiếp giữa Client, AuthController, UserService và CSDL SQL Server khi thực hiện kiểm tra mật khẩu bằng thuật toán BCrypt và sinh Token JWT:")
add_diagram_image(doc, img("sd_auth"), "Hình 4.1: Sơ đồ tuần tự SD-01: Xác thực người dùng & Cấp phát JWT Bearer Token", width_inch=6.1)

add_heading_2(doc, "4.2 SD-02: Đăng tin BĐS với cơ chế kiểm tra KYC Gatekeeping")
add_body_paragraph(doc, "Sơ đồ SD-02 chi tiết hóa việc chặn đứng các yêu cầu tạo tin không hợp lệ bằng mã phản hồi HTTP 403 (KYC_REQUIRED) hoặc HTTP 400 (PUSH_LIMIT_REACHED):")
add_diagram_image(doc, img("sd_create_listing"), "Hình 4.2: Sơ đồ tuần tự SD-02: Đăng tin BĐS kèm rào chắn kiểm tra điều kiện KYC", width_inch=6.1)

add_heading_2(doc, "4.3 SD-03: Nộp hồ sơ KYC & Quản trị viên thẩm định phê duyệt")
add_body_paragraph(doc, "Sơ đồ SD-03 phân rã thành 2 giai đoạn rõ rệt: Giai đoạn người dùng nộp mã OTP, ảnh CCCD, MST và Giai đoạn Admin truy vấn danh sách pending để phê duyệt cấp tích xanh:")
add_diagram_image(doc, img("sd_kyc_submit"), "Hình 4.3: Sơ đồ tuần tự SD-03: Nộp hồ sơ KYC & Phê duyệt bởi Quản trị viên", width_inch=6.1)

add_heading_2(doc, "4.4 SD-04: Mua gói dịch vụ & Trừ hạn mức khi đẩy tin lên đầu trang")
add_body_paragraph(doc, "Sơ đồ SD-04 mô tả quá trình cộng số lượt đẩy tin khi thanh toán thành công và luồng trừ lượt đẩy đồng thời cập nhật trường PriorityTime trong bảng Listings:")
add_diagram_image(doc, img("sd_push_listing"), "Hình 4.4: Sơ đồ tuần tự SD-04: Mua gói đẩy tin & Thực thi trừ lượt đẩy tin", width_inch=6.1)

add_heading_2(doc, "4.5 SD-05: Tìm kiếm & Lọc Bất động sản đa tiêu chí")
add_body_paragraph(doc, "Sơ đồ SD-05 mô tả cách ListingsController nhận tham số bộ lọc, xây dựng câu truy vấn động trên IQueryable và trả về tập dữ liệu được sắp xếp ưu tiên:")
add_diagram_image(doc, img("sd_search_filter"), "Hình 4.5: Sơ đồ tuần tự SD-05: Tìm kiếm & Lọc BĐS đa tiêu chí", width_inch=6.1)

add_heading_2(doc, "4.6 SD-06: Đặt lịch hẹn xem nhà & Chủ nhà gửi phản hồi qua CRM Mini")
add_body_paragraph(doc, "Sơ đồ SD-06 thể hiện luồng giao tiếp hai chiều giữa Khách mua và Chủ nhà thông qua bảng trung gian Leads và các API tiếp nhận, phản hồi lời nhắn:")
add_diagram_image(doc, img("sd_lead_schedule"), "Hình 4.6: Sơ đồ tuần tự SD-06: Đặt lịch xem nhà & Chủ nhà gửi phản hồi trực tiếp", width_inch=6.1)

doc.add_page_break()

# ==============================================================================
# PHẦN 5: SƠ ĐỒ LỚP (CLASS DIAGRAM) ÁNH XẠ TỪ C# CODE
# ==============================================================================
add_heading_1(doc, "PHẦN 5: SƠ ĐỒ LỚP (CLASS DIAGRAM) ÁNH XẠ TỪ C# CODE")

add_heading_2(doc, "5.1 Sơ đồ Class Diagram thực thể dữ liệu (Domain Entities)")
add_body_paragraph(doc, "Sơ đồ thực thể ánh xạ trực tiếp từ mã nguồn C# trong thư mục Models (User.cs, Listing.cs, Lead.cs, Report.cs, KycRequest.cs, Enums.cs), thể hiện đầy đủ các thuộc tính, khóa chính, khóa ngoại và mối quan hệ giữa các bảng:")
add_diagram_image(doc, img("class_domain"), "Hình 5.1: Sơ đồ Class Diagram thực thể dữ liệu Domain Entities trong C#", width_inch=6.3)

add_heading_2(doc, "5.2 Sơ đồ Class Diagram tầng ứng dụng (Services & Controllers)")
add_body_paragraph(doc, "Sơ đồ tầng ứng dụng thể hiện cấu trúc các Controller Web API kế thừa từ ControllerBase, tương tác với tầng Service thông qua Interface và truy cập dữ liệu qua DbContext:")
add_diagram_image(doc, img("class_services_controllers"), "Hình 5.2: Sơ đồ Class Diagram tầng điều khiển Controllers & Services", width_inch=6.3)

add_heading_2(doc, "5.3 Bảng từ điển dữ liệu chi tiết (Data Dictionary)")
add_body_paragraph(doc, "Đặc tả chi tiết các thuộc tính cốt lõi trong cơ sở dữ liệu hệ thống:")

tbl_dict = doc.add_table(rows=16, cols=5)
dict_headers = ["Tên bảng", "Tên trường (Column)", "Kiểu dữ liệu", "Ràng buộc", "Mục đích nghiệp vụ"]
for j, h in enumerate(dict_headers):
    tbl_dict.cell(0, j).paragraphs[0].add_run(h)

dict_data = [
    ("Users", "Id", "INT", "PK, Identity(1,1)", "Khóa chính định danh tài khoản"),
    ("Users", "Email", "NVARCHAR(100)", "Unique, Not Null", "Tài khoản đăng nhập hệ thống"),
    ("Users", "PasswordHash", "NVARCHAR(MAX)", "Not Null", "Mật khẩu mã hóa BCrypt"),
    ("Users", "Role", "NVARCHAR(50)", "Not Null, Default 'Buyer'", "Vai trò người dùng (Admin, Buyer, Seller...)"),
    ("Users", "IsVerified", "BIT", "Not Null, Default 0", "Cờ xác thực định danh KYC (1: Đã duyệt)"),
    ("Users", "RemainingPushes", "INT", "Not Null, Default 5", "Số lượt đẩy tin còn lại của tài khoản"),
    ("Users", "CurrentPackage", "NVARCHAR(100)", "Nullable", "Gói hội viên hoặc gói lẻ đang kích hoạt"),
    ("Listings", "Id", "INT", "PK, Identity(1,1)", "Khóa chính tin đăng bất động sản"),
    ("Listings", "Title", "NVARCHAR(200)", "Not Null", "Tiêu đề tin đăng BĐS"),
    ("Listings", "Price", "DECIMAL(18,2)", "Not Null", "Giá bán hoặc giá cho thuê niêm yết"),
    ("Listings", "OwnerId", "INT", "FK -> Users(Id)", "Mã người đăng / chủ sở hữu BĐS"),
    ("Listings", "Status", "NVARCHAR(50)", "Default 'Pending'", "Trạng thái tin (Pending, Approved, Rejected)"),
    ("Listings", "PriorityTime", "DATETIME2", "Nullable", "Thời điểm đẩy tin lên đầu trang kết quả"),
    ("Leads", "ListingId", "INT", "FK -> Listings(Id)", "Bất động sản khách quan tâm đặt lịch"),
    ("KycRequests", "Status", "NVARCHAR(50)", "Default 'PENDING'", "Trạng thái hồ sơ KYC (PENDING, APPROVED...)")
]
for i, row in enumerate(dict_data, start=1):
    for j, val in enumerate(row):
        tbl_dict.cell(i, j).paragraphs[0].add_run(val)
style_table(tbl_dict, [1.1, 1.3, 1.2, 1.4, 2.0], header_bg="1E3A8A", alt_bg="F8FAFC")

doc.add_page_break()

# ==============================================================================
# PHẦN 6: SƠ ĐỒ LUỒNG DỮ LIỆU (DATA FLOW DIAGRAMS - DFD)
# ==============================================================================
add_heading_1(doc, "PHẦN 6: SƠ ĐỒ LUỒNG DỮ LIỆU (DATA FLOW DIAGRAMS - DFD)")

add_heading_2(doc, "6.1 Sơ đồ ngữ cảnh hệ thống (DFD Mức 0)")
add_body_paragraph(doc, "Sơ đồ DFD Mức 0 định vị hệ thống Sàn Giao Dịch Bất Động Sản là một khối xử lý trung tâm, xác định toàn bộ các luồng thông tin vào (Inputs) và luồng thông tin ra (Outputs) với các thực thể ngoài:")
add_diagram_image(doc, img("dfd_level_0"), "Hình 6.1: Sơ đồ luồng dữ liệu DFD Mức 0 (Context Diagram) hệ thống Sàn BĐS", width_inch=6.1)

add_heading_2(doc, "6.2 Sơ đồ phân rã chức năng (DFD Mức 1)")
add_body_paragraph(doc, "Sơ đồ DFD Mức 1 phân rã hệ thống thành 5 tiến trình nghiệp vụ độc lập, tương tác với 6 kho dữ liệu (Data Stores):")
add_diagram_image(doc, img("dfd_level_1"), "Hình 6.2: Sơ đồ luồng dữ liệu DFD Mức 1 phân rã 5 tiến trình cốt lõi", width_inch=6.1)

add_heading_2(doc, "6.3 Bảng mô tả luồng dữ liệu và kho dữ liệu")
tbl_dfd = doc.add_table(rows=6, cols=4)
dfd_headers = ["Tiến trình (Process)", "Kho dữ liệu liên kết", "Luồng dữ liệu vào (Input)", "Luồng dữ liệu ra (Output)"]
for j, h in enumerate(dfd_headers):
    tbl_dfd.cell(0, j).paragraphs[0].add_run(h)

dfd_rows = [
    ("1.0 Quản lý Xác thực & Phân quyền", "D1: Users", "Email, mật khẩu, yêu cầu đổi vai trò", "Mã JWT Bearer Token, thông tin profile"),
    ("2.0 Quản lý Xác minh KYC", "D1: Users\nD2: KycRequests", "Mã OTP, ảnh CCCD 2 mặt, Mã số thuế, lệnh duyệt Admin", "Huy hiệu xác minh IsVerified, quyền đăng tin"),
    ("3.0 Quản lý Tin đăng & Kiểm duyệt", "D1: Users\nD3: Listings", "Dữ liệu tin BĐS, ảnh thực tế, lệnh duyệt/từ chối", "Tin công khai Approved, kết quả tìm kiếm BĐS"),
    ("4.0 Quản lý Gói dịch vụ & Doanh thu", "D1: Users\nD4: Doanh thu & Sổ cái", "Gói chọn mua, xác nhận thanh toán VNPay/MoMo", "Cộng số lượt RemainingPushes, báo cáo doanh thu"),
    ("5.0 Quản lý CRM & Báo cáo vi phạm", "D3: Listings\nD5: Leads\nD6: Reports", "Lịch hẹn khách gửi, phản hồi chủ nhà, đơn khiếu nại", "Thông báo lịch xem nhà, biên bản xử lý vi phạm")
]
for i, row in enumerate(dfd_rows, start=1):
    for j, val in enumerate(row):
        tbl_dfd.cell(i, j).paragraphs[0].add_run(val)
style_table(tbl_dfd, [1.8, 1.4, 2.0, 2.0], header_bg="1E3A8A", alt_bg="F8FAFC")

doc.add_page_break()

# ==============================================================================
# PHẦN 7: TỔNG KẾT & ĐÁNH GIÁ KIẾN TRÚC
# ==============================================================================
add_heading_1(doc, "PHẦN 7: TỔNG KẾT & ĐÁNH GIÁ KIẾN TRÚC")

add_heading_2(doc, "7.1 Đánh giá tính toàn vẹn và giải pháp bảo mật")
add_body_paragraph(doc, "Hệ thống Sàn Giao Dịch Bất Động Sản được thiết kế dựa trên các nguyên tắc công nghệ tiên tiến nhất của hệ sinh thái .NET 9:")
eval_points = [
    ("Bảo mật tài khoản đa tầng: ", "Mật khẩu người dùng được băm một chiều với thư viện BCrypt. Mọi truy vấn nhạy cảm đều yêu cầu Header Authorization mang mã JWT Token được kiểm tra chữ ký đối xứng (HMAC-SHA256) tại tầng Middleware."),
    ("Rào chắn Gatekeeping ngăn chặn tin rác: ", "Hệ thống kiểm tra đồng thời cờ Role và cờ IsVerified tại controller. Người dùng chưa xác minh danh tính sẽ không thể can thiệp vào API đăng tin kể cả khi cố tình gửi request trực tiếp bằng Postman."),
    ("Toàn vẹn dữ liệu tài chính & lượt đẩy: ", "Giao dịch mua gói được đồng bộ tức thì vào số dư lượt đẩy tin (RemainingPushes) và sổ cái doanh thu của Quản trị viên, ngăn ngừa tình trạng thất thoát hoặc sai lệch số liệu."),
    ("Bảo vệ chống tấn công SQL Injection & XSS: ", "Entity Framework Core sử dụng Parameterized Query 100%, kết hợp chuẩn hóa dữ liệu đầu vào loại bỏ nguy cơ chèn mã độc vào cơ sở dữ liệu.")
]
for p_title, p_desc in eval_points:
    add_body_paragraph(doc, p_desc, bold_prefix=p_title, space_after=4)

add_heading_2(doc, "7.2 Định hướng phát triển & Khả năng mở rộng (Scalability)")
add_body_paragraph(doc, 
    "Trong các giai đoạn phát triển tiếp theo, hệ thống sẵn sàng mở rộng với các module nâng cao:\n"
    "1. Tích hợp AI Định giá nhà đất tự động dựa trên học máy (Machine Learning) phân tích dữ liệu lịch sử giá bán cùng khu vực.\n"
    "2. Ứng dụng công nghệ thực tế ảo VR 360 Tour cho phép khách hàng tham quan không gian nhà 3D trực tuyến trước khi đặt lịch thực tế.\n"
    "3. Tích hợp cổng thanh toán trực tiếp qua Ngân lượng, PayOS và quét mã VietQR tự động khớp lệnh giao dịch theo thời gian thực (Webhook callbacks).\n"
    "4. Phân tán cơ sở dữ liệu (Database Sharding / Read-Replica) và ứng dụng Redis Caching để tăng tốc độ phản hồi tìm kiếm lên dưới 50ms."
)

add_callout(doc,
    "Báo cáo phân tích thiết kế này đã được lập trình tự động bằng Python script, quét toàn bộ mã nguồn thực tế của dự án, biên dịch 20 sơ đồ chuẩn PlantUML sang hình ảnh PNG chất lượng cao thông qua API Kroki và nhúng trực tiếp vào văn bản.",
    title="KẾT LUẬN TỰ ĐỘNG HÓA TÀI LIỆU"
)

# Lưu file Word
doc.save(OUTPUT_DOCX)
print(f"\n========================================================")
print(f">>> ĐÃ TẠO THÀNH CÔNG FILE WORD: {OUTPUT_DOCX}")
print(f">>> KÍCH THƯỚC FILE: {os.path.getsize(OUTPUT_DOCX):,} bytes")
print(f"========================================================")
