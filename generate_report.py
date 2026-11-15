import os
import sys
import time
import requests
import docx
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_ALIGN_VERTICAL
from docx.oxml import parse_xml, OxmlElement
from docx.oxml.ns import nsdecls, qn

DIAGRAM_DIR = "diagrams_cache"
os.makedirs(DIAGRAM_DIR, exist_ok=True)

# -------------------------------------------------------------
# 1. HÀM GỌI API RENDER PLANTUML THÀNH ẢNH PNG
# -------------------------------------------------------------
def render_plantuml_to_png(puml_code, output_path):
    if os.path.exists(output_path) and os.path.getsize(output_path) > 1000:
        print(f"  [Cache hit] {output_path}")
        return output_path

    kroki_url = "https://kroki.io/plantuml/png"
    headers = {"Content-Type": "text/plain; charset=utf-8"}
    
    for attempt in range(1, 4):
        try:
            print(f"  [Rendering attempt {attempt}] {output_path}...")
            resp = requests.post(kroki_url, data=puml_code.encode("utf-8"), headers=headers, timeout=25)
            if resp.status_code == 200 and len(resp.content) > 500:
                with open(output_path, "wb") as f:
                    f.write(resp.content)
                print(f"  -> SUCCESS ({len(resp.content)} bytes)")
                return output_path
            else:
                print(f"  -> HTTP {resp.status_code}: {resp.text[:100]}")
        except Exception as e:
            print(f"  -> Error: {e}")
            time.sleep(2)
            
    print(f"  [WARN] Failed to render {output_path}")
    return None

# -------------------------------------------------------------
# 2. HỆ THỐNG MÃ NGUỒN PLANTUML CHO TẤT CẢ CÁC SƠ ĐỒ
# -------------------------------------------------------------
DIAGRAMS = {
    # 2.1 Use Case Tổng quát
    "uc_general": '''@startuml
skinparam backgroundColor #FFFFFF
skinparam defaultFontName Arial
skinparam defaultFontSize 11
skinparam roundcorner 10
skinparam shadowing false

skinparam actor {
    BackgroundColor #EFF6FF
    BorderColor #1E3A8A
    FontColor #1E3A8A
}
skinparam usecase {
    BackgroundColor #F0FDFA
    BorderColor #0F766E
    FontColor #134E4A
}

left to right direction

actor "Khách vãng lai\\n(Guest)" as Guest
actor "Người mua BĐS\\n(Buyer)" as Buyer
actor "Người thuê BĐS\\n(Tenant)" as Tenant
actor "Người bán BĐS\\n(Seller)" as Seller
actor "Người cho thuê\\n(Landlord)" as Landlord
actor "Môi giới BĐS\\n(Agent / Broker)" as Agent
actor "Quản trị viên\\n(Admin)" as Admin
actor "Cổng thanh toán\\n(VNPay / MoMo)" as Payment
actor "Tổng đài SMS OTP" as SMS

Guest <|-- Buyer
Guest <|-- Tenant
Buyer <|-- Seller
Tenant <|-- Landlord
Seller <|-- Agent

rectangle "HỆ THỐNG SÀN GIAO DỊCH BẤT ĐỘNG SẢN (BATDONGSAN.VN)" {
    usecase "UC01: Đăng ký & Đăng nhập\\n(JWT Token, chọn vai trò)" as UC_Auth
    usecase "UC02: Tìm kiếm & Lọc BĐS\\n(Đa tiêu chí: Giá, Vị trí, Diện tích)" as UC_Search
    usecase "UC03: Xem chi tiết BĐS & Thư viện ảnh" as UC_Detail
    usecase "UC04: Gửi yêu cầu liên hệ / Đặt lịch xem nhà" as UC_Lead
    usecase "UC05: Báo cáo vi phạm tin đăng (Report)" as UC_Report
    usecase "UC06: Xác minh danh tính KYC\\n(OTP + CCCD 2 mặt + MST)" as UC_KYC
    usecase "UC07: Đăng tin BĐS mới\\n(Gatekeeping check KYC & Quota)" as UC_Post
    usecase "UC08: Mua gói đẩy tin & Hội viên tháng" as UC_Buy
    usecase "UC09: Đẩy tin lên đầu trang (Push Listing)" as UC_Push
    usecase "UC10: Quản lý khách hàng tiềm năng (CRM Mini)" as UC_CRM
    usecase "UC11: Kiểm duyệt tin đăng (Duyệt/Từ chối)" as UC_ModListing
    usecase "UC12: Thẩm định & Phê duyệt hồ sơ KYC" as UC_ModKYC
    usecase "UC13: Xử lý báo cáo vi phạm tin đăng" as UC_ModReport
    usecase "UC14: Quản lý Doanh thu & Báo cáo thị trường" as UC_Revenue
}

Guest --> UC_Auth
Guest --> UC_Search
Guest --> UC_Detail

Buyer --> UC_Lead
Buyer --> UC_Report

Seller --> UC_KYC
Seller --> UC_Post
Seller --> UC_Buy
Seller --> UC_Push
Seller --> UC_CRM

Admin --> UC_ModListing
Admin --> UC_ModKYC
Admin --> UC_ModReport
Admin --> UC_Revenue

UC_KYC ..> SMS : <<gọi OTP>>
UC_Buy ..> Payment : <<thanh toán>>
UC_Post ..> UC_KYC : <<include / kiểm tra rào chắn>>
@enduml''',

    # 2.2.1 Use Case Người mua / thuê
    "uc_buyer_tenant": '''@startuml
skinparam backgroundColor #FFFFFF
skinparam defaultFontName Arial
skinparam roundcorner 8
skinparam shadowing false

skinparam actor {
    BackgroundColor #EFF6FF
    BorderColor #1E3A8A
}
skinparam usecase {
    BackgroundColor #FEF3C7
    BorderColor #D97706
}

left to right direction

actor "Người mua (Buyer)\\nNgười thuê (Tenant)" as User

rectangle "Phân hệ Người Mua & Thuê Bất Động Sản" {
    usecase "Tìm kiếm BĐS theo từ khóa" as UC_SearchKey
    usecase "Lọc BĐS nâng cao\\n(Khoảng giá, diện tích, số PN, hướng)" as UC_Filter
    usecase "Xem chi tiết tin BĐS\\n(Ảnh slider, pháp lý, tiện ích)" as UC_View
    usecase "Lưu tin BĐS yêu thích (Bookmark)" as UC_Save
    usecase "Đặt lịch hẹn xem BĐS thực tế" as UC_Schedule
    usecase "Gửi yêu cầu tư vấn / Vay vốn ngân hàng" as UC_Consult
    usecase "Xem phản hồi từ Chủ nhà / Môi giới" as UC_ViewFeedback
    usecase "Báo cáo tin đăng sai lệch / lừa đảo" as UC_Report
}

User --> UC_SearchKey
User --> UC_Filter
User --> UC_View
User --> UC_Save
User --> UC_Schedule
User --> UC_Consult
User --> UC_ViewFeedback
User --> UC_Report

UC_Schedule ..> UC_View : <<extend>>
UC_Consult ..> UC_View : <<extend>>
@enduml''',

    # 2.2.2 Use Case Người bán & Môi giới
    "uc_seller_agent": '''@startuml
skinparam backgroundColor #FFFFFF
skinparam defaultFontName Arial
skinparam roundcorner 8
skinparam shadowing false

skinparam actor {
    BackgroundColor #F0FDF4
    BorderColor #16A34A
}
skinparam usecase {
    BackgroundColor #F0FDFA
    BorderColor #0D9488
}

left to right direction

actor "Người bán (Seller)\\nMôi giới (Agent)" as Seller

rectangle "Phân hệ Người Bán & Môi Giới BĐS" {
    usecase "Tạo tin đăng BĐS mới\\n(Nhập thông tin, upload ảnh, địa chỉ)" as UC_Create
    usecase "Quản lý danh sách tin đã đăng" as UC_Manage
    usecase "Sửa thông tin / Ẩn tin đăng" as UC_Edit
    usecase "Đẩy tin lên đầu trang (Push Listing)" as UC_Push
    usecase "Mua Gói đẩy tin lẻ (1, 3, 4, 10 lượt)" as UC_BuyRetail
    usecase "Mua Gói hội viên tháng (Cơ bản, Tiêu chuẩn, Cao cấp)" as UC_BuyMonthly
    usecase "Theo dõi khách hàng tiềm năng (CRM Mini)" as UC_CRMList
    usecase "Phản hồi lịch hẹn xem nhà cho khách" as UC_CRMReply
    usecase "Đổi vai trò tài khoản linh hoạt" as UC_SwitchRole
}

Seller --> UC_Create
Seller --> UC_Manage
Seller --> UC_Edit
Seller --> UC_Push
Seller --> UC_BuyRetail
Seller --> UC_BuyMonthly
Seller --> UC_CRMList
Seller --> UC_CRMReply
Seller --> UC_SwitchRole

UC_Push ..> UC_Manage : <<extend>>
UC_Push ..> UC_BuyRetail : <<khi hết lượt>>
@enduml''',

    # 2.2.3 Use Case KYC
    "uc_kyc": '''@startuml
skinparam backgroundColor #FFFFFF
skinparam defaultFontName Arial
skinparam roundcorner 8
skinparam shadowing false

skinparam actor {
    BackgroundColor #FEF2F2
    BorderColor #DC2626
}
skinparam usecase {
    BackgroundColor #EFF6FF
    BorderColor #2563EB
}

left to right direction

actor "Người dùng muốn đăng tin\\n(Seller / Landlord / Agent)" as User
actor "Quản trị viên (Admin)" as Admin
actor "Hệ thống SMS OTP" as SMS

rectangle "Phân hệ Xác Minh Danh Tính (KYC) & Gatekeeping" {
    usecase "Yêu cầu gửi mã OTP số điện thoại" as UC_SendOtp
    usecase "Nhập mã OTP xác thực SĐT" as UC_VerifyOtp
    usecase "Tải lên ảnh CCCD mặt trước & mặt sau" as UC_UploadCCCD
    usecase "Khai báo Mã số thuế cá nhân/doanh nghiệp" as UC_Tax
    usecase "Khai báo Chứng chỉ hành nghề môi giới BĐS\\n(Bắt buộc nếu là Agent)" as UC_BrokerCert
    usecase "Nộp hồ sơ duyệt KYC (Submit Profile)" as UC_Submit
    usecase "Tra cứu trạng thái duyệt KYC cá nhân" as UC_Status
    usecase "Xem danh sách hồ sơ KYC chờ duyệt" as UC_AdminList
    usecase "Phê duyệt hồ sơ KYC (Mở quyền đăng tin)" as UC_AdminApprove
    usecase "Từ chối hồ sơ KYC (Ghi rõ lý do)" as UC_AdminReject
}

User --> UC_SendOtp
User --> UC_VerifyOtp
User --> UC_UploadCCCD
User --> UC_Tax
User --> UC_BrokerCert
User --> UC_Submit
User --> UC_Status

Admin --> UC_AdminList
Admin --> UC_AdminApprove
Admin --> UC_AdminReject

UC_SendOtp ..> SMS : <<gửi SMS 6 số>>
UC_Submit ..> UC_VerifyOtp : <<include>>
UC_Submit ..> UC_UploadCCCD : <<include>>
@enduml''',

    # 2.2.4 Use Case Admin
    "uc_admin": '''@startuml
skinparam backgroundColor #FFFFFF
skinparam defaultFontName Arial
skinparam roundcorner 8
skinparam shadowing false

skinparam actor {
    BackgroundColor #FAF5FF
    BorderColor #7C3AED
}
skinparam usecase {
    BackgroundColor #FDF4FF
    BorderColor #C026D3
}

left to right direction

actor "Quản trị viên (Admin)" as Admin

rectangle "Cổng Quản Trị Hệ Thống (Admin Portal)" {
    usecase "Xem danh sách tin đăng chờ duyệt" as UC_PendingList
    usecase "Phê duyệt tin đăng BĐS (Approve)" as UC_ApproveList
    usecase "Từ chối duyệt tin (Kèm lý do: giá ảo, ảnh sai...)" as UC_RejectList
    usecase "Thẩm định hồ sơ định danh KYC" as UC_KycReview
    usecase "Xem danh sách báo cáo vi phạm (Reports)" as UC_ViewReports
    usecase "Xử lý báo cáo (Đã xử lý / Bác bỏ)" as UC_ResolveReport
    usecase "Xem tổng doanh thu & chi tiết từng gói" as UC_Revenue
    usecase "Xem lịch sử giao dịch thanh toán" as UC_Transactions
    usecase "Xem phân tích xu hướng thị trường BĐS" as UC_Trends
}

Admin --> UC_PendingList
Admin --> UC_ApproveList
Admin --> UC_RejectList
Admin --> UC_KycReview
Admin --> UC_ViewReports
Admin --> UC_ResolveReport
Admin --> UC_Revenue
Admin --> UC_Transactions
Admin --> UC_Trends
@enduml''',

    # 3.1 Activity Diagram: KYC Gatekeeping
    "ad_kyc": '''@startuml
skinparam backgroundColor #FFFFFF
skinparam defaultFontName Arial
skinparam roundcorner 10
skinparam shadowing false

skinparam activity {
    BackgroundColor #EFF6FF
    BorderColor #2563EB
    FontColor #1E3A8A
}
skinparam decision {
    BackgroundColor #FEF3C7
    BorderColor #D97706
}

|Người dùng|
start
:Người dùng bấm "Đăng tin mới";
:Hệ thống kiểm tra thông tin tài khoản;

if (Vai trò có quyền đăng tin\\n(Seller / Landlord / Agent)?) then (Không)
    :Thông báo yêu cầu chuyển đổi vai trò;
    :Mở Modal chọn vai trò phù hợp;
    stop
else (Có)
endif

if (Tài khoản đã hoàn tất xác minh KYC\\n(IsVerified == true)?) then (Đã duyệt)
    :Kiểm tra hạn mức lượt đẩy/đăng tin;
    :Cho phép mở Form tạo tin đăng;
    stop
else (Chưa duyệt / Pending)
    :Kích hoạt Rào chắn Gatekeeping (HTTP 403);
    :Hiển thị màn hình Xác minh danh tính KYC;
    
    :Người dùng nhập Số điện thoại;
    :Hệ thống tạo mã OTP 6 chữ số ngẫu nhiên;
    :Gửi OTP về SĐT người dùng;
    
    :Người dùng nhập mã OTP;
    if (Mã OTP hợp lệ?) then (Đúng)
        :Xác nhận PhoneVerified = true;
    else (Sai)
        :Báo lỗi mã OTP không đúng;
        stop
    endif
    
    :Tải lên ảnh CCCD mặt trước & mặt sau;
    :Nhập Mã số thuế cá nhân / doanh nghiệp;
    if (Vai trò là Môi giới (Agent)?) then (Có)
        :Tải lên Chứng chỉ hành nghề BĐS;
    else (Không)
    endif
    
    :Bấm "Nộp hồ sơ KYC";
    :Hệ thống lưu trạng thái PENDING;
    
    |Quản trị viên (Admin)|
    :Admin truy cập tab "Xác minh KYC";
    :Kiểm tra CCCD, đối chiếu khuôn mặt, MST;
    if (Hồ sơ đầy đủ & hợp lệ?) then (Duyệt)
        :Bấm "Phê duyệt hồ sơ";
        :Cập nhật IsVerified = true, KycStatus = 'Approved';
        :Gửi thông báo mở khóa quyền đăng tin;
    else (Không đạt)
        :Bấm "Từ chối" & nhập lý do vi phạm;
        :Cập nhật KycStatus = 'Rejected';
        :Yêu cầu người dùng nộp lại hồ sơ;
        stop
    endif
    
    |Người dùng|
    :Tài khoản được mở khóa quyền Đăng tin 100%;
    stop
endif
@enduml''',

    # 3.2 Activity Diagram: Đăng tin & Kiểm duyệt
    "ad_listing": '''@startuml
skinparam backgroundColor #FFFFFF
skinparam defaultFontName Arial
skinparam roundcorner 10
skinparam shadowing false

|Người đăng tin|
start
:Truy cập trang đăng tin BĐS;
:Nhập tiêu đề, mô tả, khoảng giá, diện tích;
:Chọn vị trí Tỉnh/Thành, Quận/Huyện, Địa chỉ chi tiết;
:Chọn số phòng ngủ, phòng tắm, hướng nhà;
:Tải lên từ 3 - 6 hình ảnh thực tế;
:Bấm "Gửi tin đăng";

|Backend API|
:Kiểm tra tính hợp lệ dữ liệu (Validate Model);
:Kiểm tra quyền người dùng (JWT Claim & KYC);
if (Đầy đủ điều kiện?) then (Hợp lệ)
    :Tạo bản ghi Listing (Status = 'Pending');
    :Lưu đường dẫn ảnh vào Database;
    :Phản hồi mã 201 Created;
else (Thiếu điều kiện)
    :Báo lỗi và yêu cầu bổ sung thông tin;
    stop
endif

|Quản trị viên (Admin)|
:Admin vào danh sách "Tin chờ duyệt";
:Kiểm tra nội dung, hình ảnh, tính xác thực của giá;
if (Tin đạt chuẩn quy định sàn?) then (Duyệt)
    :Admin bấm "Duyệt tin";
    :Cập nhật Listing Status = 'Approved';
    :Tin hiển thị trên trang chủ & tìm kiếm;
else (Vi phạm quy định)
    :Admin chọn lý do từ chối\\n(Kê giá ảo, ảnh mượn, sai địa chỉ...);
    :Cập nhật Listing Status = 'Rejected';
    :Lưu lý do vào RejectReason;
    :Gửi thông báo lý do về cho người đăng;
endif
stop
@enduml''',

    # 3.3 Activity Diagram: Mua gói & Đẩy tin
    "ad_push_package": '''@startuml
skinparam backgroundColor #FFFFFF
skinparam defaultFontName Arial
skinparam roundcorner 10
skinparam shadowing false

|Người bán / Môi giới|
start
:Xem danh sách "Tin đăng của tôi";
:Chọn một bất động sản cần đẩy top;
:Bấm nút "Đẩy tin lên đầu trang";

|Backend API|
:Truy vấn RemainingPushes của người dùng;
if (RemainingPushes > 0?) then (Còn lượt)
    :Trừ 1 lượt đẩy tin (RemainingPushes -= 1);
    :Cập nhật PriorityTime = GETDATE();
    :Đẩy tin lên vị trí ưu tiên đầu trang tìm kiếm;
    :Thông báo đẩy tin thành công;
    stop
else (Hết lượt)
    :Thông báo hết lượt đẩy tin;
    :Điều hướng sang trang Bảng giá (packages.html);
endif

|Người bán / Môi giới|
:Xem danh mục các gói:\\n- Gói hội viên tháng (Cơ bản, Tiêu chuẩn, Cao cấp)\\n- Gói đẩy lẻ (1 lần, 3 lần, 4 lần, 10 lần vĩnh viễn);
:Chọn gói dịch vụ phù hợp;
:Chọn phương thức thanh toán\\n(VNPay QR / MoMo / Chuyển khoản VietQR);
:Xác nhận thanh toán;

|Cổng Thanh Toán & Backend|
:Mô phỏng xử lý giao dịch thanh toán thành công;
:Cộng số lượt đẩy tin tương ứng vào tài khoản;
:Cập nhật CurrentPackage của người dùng;
:Ghi nhận giao dịch vào sổ cái doanh thu Admin;
:Quay lại danh sách tin đăng;
:Thực hiện đẩy tin thành công;
stop
@enduml''',

    # 3.4 Activity Diagram: Lead & CRM Mini
    "ad_lead_crm": '''@startuml
skinparam backgroundColor #FFFFFF
skinparam defaultFontName Arial
skinparam roundcorner 10
skinparam shadowing false

|Khách mua / Khách thuê|
start
:Xem chi tiết bất động sản (property_detail.html);
:Điền Form "Đặt lịch hẹn xem nhà / Tư vấn";
:Nhập Họ tên, Số điện thoại, Email, Giờ hẹn và Lời nhắn;
:Bấm "Gửi thông tin liên hệ";

|Backend API|
:Xác thực thông tin khách hàng;
:Tạo bản ghi Lead mới (Status = 'NEW');
:Gán OwnerId = người sở hữu tin đăng;
:Lưu thời gian hẹn và ghi chú vào Database;

|Chủ nhà / Môi giới|
:Vào hồ sơ cá nhân -> Tab "CRM Khách hàng tiềm năng";
:Nhận thông báo có khách hàng mới đặt lịch;
:Xem chi tiết thông tin và nhu cầu của khách;
:Soạn tin nhắn phản hồi trực tiếp\\n(Xác nhận giờ đón, cung cấp pháp lý, tư vấn vay);
:Bấm "Gửi phản hồi cho khách";

|Backend API|
:Cập nhật Lead Status = 'VIEWING' / 'CONSULTING';
:Lưu ResponseMessage và RespondedAt;

|Khách mua / Khách thuê|
:Truy cập mục "Yêu cầu đã gửi & Phản hồi từ Chủ nhà";
:Xem phản hồi chính thức từ Chủ nhà / Môi giới;
:Liên hệ điện thoại chốt lịch hẹn thực tế;
stop
@enduml''',

    # 3.5 Activity Diagram: Báo cáo vi phạm
    "ad_report": '''@startuml
skinparam backgroundColor #FFFFFF
skinparam defaultFontName Arial
skinparam roundcorner 10
skinparam shadowing false

|Người dùng / Khách xem tin|
start
:Phát hiện tin đăng vi phạm trên web;
:Bấm nút "Báo cáo vi phạm tin đăng";
:Chọn lý do vi phạm (Kê giá, ảnh sai, BĐS đã bán...);
:Nhập mô tả chi tiết bằng chứng và số điện thoại;
:Bấm "Gửi báo cáo vi phạm";

|Backend API|
:Lưu bản ghi Report (Status = 'Pending');
:Gắn ListingId của bất động sản bị phản ánh;

|Quản trị viên (Admin)|
:Vào mục "Xử lý báo cáo vi phạm" trên trang Admin;
:Xem chi tiết khiếu nại của người dùng và tin đăng liên quan;
:Đối chiếu bằng chứng và kiểm tra thực tế;
if (Báo cáo đúng sự thật?) then (Vi phạm)
    :Hạ tin đăng khỏi sàn (Status = 'Rejected');
    :Cập nhật trạng thái báo cáo = 'Resolved';
    :Gửi cảnh cáo tới chủ tài khoản đăng tin;
else (Báo cáo sai lệch / spam)
    :Bác bỏ báo cáo (Status = 'Dismissed');
    :Giữ nguyên trạng thái tin đăng hợp lệ;
endif
stop
@enduml''',

    # 4.1 Sequence Diagram: Auth & JWT
    "sd_auth": '''@startuml
skinparam backgroundColor #FFFFFF
skinparam defaultFontName Arial
skinparam roundcorner 8
skinparam shadowing false

actor "Người dùng" as User
participant "Trình duyệt (Frontend)" as Client
participant "AuthController" as AuthCtrl
participant "IUserService" as UserSvc
database "SQL Server (AppDbContext)" as DB

User -> Client: Nhập Email & Mật khẩu
Client -> AuthCtrl: POST /api/auth/login {email, password}
activate AuthCtrl

AuthCtrl -> UserSvc: AuthenticateAsync(email, password)
activate UserSvc

UserSvc -> DB: Users.FirstOrDefaultAsync(u => u.Email == email)
DB --> UserSvc: User Entity (PasswordHash, Role, IsVerified...)

UserSvc -> UserSvc: BCrypt.Verify(password, user.PasswordHash)
alt Mật khẩu không chính xác
    UserSvc --> AuthCtrl: null
    AuthCtrl --> Client: 401 Unauthorized ("Email hoặc mật khẩu không đúng")
    Client --> User: Hiển thị thông báo đăng nhập thất bại
else Mật khẩu hợp lệ
    UserSvc -> UserSvc: GenerateJwtToken(user)\\n(Claims: sub, email, role, fullName)
    UserSvc --> AuthCtrl: LoginResponseDto (AccessToken, ExpireTime, Role)
    deactivate UserSvc
    
    AuthCtrl --> Client: 200 OK { accessToken, role, fullName }
    deactivate AuthCtrl
    
    Client -> Client: Lưu Token vào LocalStorage
    Client --> User: Điều hướng vào trang Dashboard theo vai trò
end
@enduml''',

    # 4.2 Sequence Diagram: Đăng tin & KYC Gatekeeping
    "sd_create_listing": '''@startuml
skinparam backgroundColor #FFFFFF
skinparam defaultFontName Arial
skinparam roundcorner 8
skinparam shadowing false

actor "Chủ nhà / Môi giới" as Seller
participant "Frontend UI" as UI
participant "ListingsController" as ListCtrl
participant "AppDbContext" as DB

Seller -> UI: Nhập form & Bấm "Đăng tin mới"
UI -> ListCtrl: POST /api/listings (Kèm JWT Token, Dữ liệu tin)
activate ListCtrl

ListCtrl -> ListCtrl: Lấy UserId từ JWT Claim (sub)
ListCtrl -> DB: Users.FindAsync(userId)
DB --> ListCtrl: user (Role, IsVerified, RemainingPushes)

alt Trường hợp 1: Tài khoản chưa duyệt KYC (IsVerified == false)
    ListCtrl --> UI: 403 Forbidden { code: "KYC_REQUIRED", message: "Yêu cầu hoàn tất xác minh CCCD & SĐT..." }
    UI --> Seller: Hiển thị Modal cảnh báo & chuyển sang tab KYC
else Trường hợp 2: Tài khoản đã duyệt KYC (IsVerified == true)
    alt Không còn lượt đăng/đẩy tin (RemainingPushes <= 0)
        ListCtrl --> UI: 400 Bad Request { code: "PUSH_LIMIT_REACHED", message: "Hết hạn mức đăng tin..." }
        UI --> Seller: Gợi ý mua thêm gói đẩy tin
    else Đủ điều kiện đăng tin
        ListCtrl -> ListCtrl: Map dữ liệu sang Entity Listing\\n(Status = 'Pending', OwnerId = userId)
        ListCtrl -> DB: Listings.Add(listing)
        ListCtrl -> DB: SaveChangesAsync()
        DB --> ListCtrl: Lưu thành công (Id mới sinh)
        ListCtrl --> UI: 201 Created { id, title, status: "Pending" }
        deactivate ListCtrl
        UI --> Seller: Thông báo: "Tin đã gửi thành công, đang chờ Admin duyệt!"
    end
end
@enduml''',

    # 4.3 Sequence Diagram: KYC Submit & Admin Approve
    "sd_kyc_submit": '''@startuml
skinparam backgroundColor #FFFFFF
skinparam defaultFontName Arial
skinparam roundcorner 8
skinparam shadowing false

actor "Người dùng" as User
actor "Quản trị viên" as Admin
participant "Frontend" as UI
participant "KycController" as KycCtrl
database "AppDbContext" as DB

== Giai đoạn 1: Xác thực OTP và Nộp hồ sơ KYC ==
User -> UI: Nhập SĐT & Bấm "Gửi mã OTP"
UI -> KycCtrl: POST /api/kyc/send-otp { phone }
KycCtrl -> KycCtrl: Tạo OTP ngẫu nhiên 6 số & lưu cache
KycCtrl --> UI: 200 OK { message: "Mã OTP đã gửi thành công" }

User -> UI: Nhập OTP + Upload CCCD 2 mặt + Mã số thuế
UI -> KycCtrl: POST /api/kyc/submit { fullName, phone, otpCode, idCardNumber, idCardFront, idCardBack, taxCode }
activate KycCtrl
KycCtrl -> KycCtrl: Kiểm tra khớp mã OTP
KycCtrl -> DB: Lưu vào bảng KycRequests (Status = 'PENDING')
KycCtrl -> DB: Cập nhật Users (KycStatus = 'Pending', PhoneVerified = true)
KycCtrl -> DB: SaveChangesAsync()
KycCtrl --> UI: 200 OK { kycId, status: "PENDING" }
deactivate KycCtrl
UI --> User: Thông báo hồ sơ đang được Ban quản trị thụ lý

== Giai đoạn 2: Quản trị viên thẩm định & Phê duyệt ==
Admin -> UI: Mở tab "Xác minh KYC" trên trang Admin
UI -> KycCtrl: GET /api/kyc/admin-pending (Header: Bearer AdminToken)
KycCtrl -> DB: KycRequests.Where(Status == 'PENDING')
DB --> KycCtrl: Danh sách hồ sơ chờ duyệt
KycCtrl --> UI: 200 OK [ danh sách KycRequests ]

Admin -> UI: Soi kỹ CCCD, kiểm tra MST & bấm "Phê duyệt"
UI -> KycCtrl: PUT /api/kyc/{id}/approve
activate KycCtrl
KycCtrl -> DB: Cập nhật KycRequest (Status = 'APPROVED', ReviewedAt = Now)
KycCtrl -> DB: Cập nhật User (IsVerified = true, KycStatus = 'Approved')
KycCtrl -> DB: SaveChangesAsync()
KycCtrl --> UI: 200 OK { success: true, message: "Đã phê duyệt KYC thành công!" }
deactivate KycCtrl
UI --> Admin: Thông báo duyệt thành công
@enduml''',

    # 4.4 Sequence Diagram: Mua gói & Đẩy tin
    "sd_push_listing": '''@startuml
skinparam backgroundColor #FFFFFF
skinparam defaultFontName Arial
skinparam roundcorner 8
skinparam shadowing false

actor "Người bán / Môi giới" as Seller
participant "Frontend" as UI
participant "SubscriptionsController" as SubCtrl
participant "ListingsController" as ListCtrl
database "AppDbContext" as DB

== Bước 1: Mua Gói Đẩy Tin (Lẻ hoặc Hội viên Tháng) ==
Seller -> UI: Chọn gói "push_owner_10" (99.000đ / 10 lượt vĩnh viễn)
UI -> SubCtrl: POST /api/subscriptions/buy { packageId: "push_owner_10", paymentMethod: "VNPay QR" }
activate SubCtrl
SubCtrl -> DB: Users.FindAsync(userId)
DB --> SubCtrl: user (RemainingPushes = 5)
SubCtrl -> SubCtrl: RemainingPushes += 10 (thành 15 lượt)
SubCtrl -> SubCtrl: CurrentPackage = "Gói Chính chủ 10 lượt (Vĩnh viễn)"
SubCtrl -> SubCtrl: Ghi nhận Transaction vào sổ cái Admin
SubCtrl -> DB: SaveChangesAsync()
SubCtrl --> UI: 200 OK { success: true, remainingPushes: 15, currentPackage: "..." }
deactivate SubCtrl
UI --> Seller: Thông báo thanh toán thành công, số lượt tăng lên 15

== Bước 2: Thực hiện Đẩy Tin Lên Đầu Trang ==
Seller -> UI: Chọn BĐS ID 49 & Bấm "Đẩy tin ngay"
UI -> ListCtrl: PUT /api/listings/49/push (Header: Bearer Token)
activate ListCtrl
ListCtrl -> DB: Listings.FirstOrDefaultAsync(l => l.Id == 49 && l.OwnerId == userId)
DB --> ListCtrl: listing
ListCtrl -> DB: Users.FindAsync(userId)
DB --> ListCtrl: user (RemainingPushes = 15)

ListCtrl -> ListCtrl: user.RemainingPushes -= 1 (còn 14)
ListCtrl -> ListCtrl: listing.PriorityTime = DateTime.UtcNow\\n(Ưu tiên đẩy lên top trang tìm kiếm)
ListCtrl -> DB: SaveChangesAsync()
ListCtrl --> UI: 200 OK { message: "Đã đẩy tin thành công!", remainingPushes: 14 }
deactivate ListCtrl
UI --> Seller: Hiệu ứng đẩy tin thành công & cập nhật số lượt còn lại: 14
@enduml''',

    # 4.5 Sequence Diagram: Search & Multi-filter
    "sd_search_filter": '''@startuml
skinparam backgroundColor #FFFFFF
skinparam defaultFontName Arial
skinparam roundcorner 8
skinparam shadowing false

actor "Người tìm kiếm BĐS" as Guest
participant "Frontend UI" as UI
participant "ListingsController" as ListCtrl
database "AppDbContext" as DB

Guest -> UI: Chọn bộ lọc: Tỉnh='Hà Nội', Giá=3-5 tỷ, Loại='Căn hộ', 2 PN
UI -> ListCtrl: GET /api/listings?city=Hà Nội&minPrice=3000000000&maxPrice=5000000000&type=Apartment&bedrooms=2
activate ListCtrl

ListCtrl -> ListCtrl: Khởi tạo IQueryable<Listing> (Status == 'Approved')
ListCtrl -> ListCtrl: query = query.Where(l => l.City.Contains("Hà Nội"))
ListCtrl -> ListCtrl: query = query.Where(l => l.Price >= 3 tỷ && l.Price <= 5 tỷ)
ListCtrl -> ListCtrl: query = query.Where(l => l.Type == PropertyType.Apartment)
ListCtrl -> ListCtrl: query = query.Where(l => l.Bedrooms >= 2)
ListCtrl -> ListCtrl: Sắp xếp ưu tiên: OrderByDescending(PriorityTime).ThenByDescending(CreatedAt)

ListCtrl -> DB: query.ToListAsync()
DB --> ListCtrl: Danh sách các BĐS thỏa mãn điều kiện

ListCtrl --> UI: 200 OK [ Danh sách ListingDto ]
deactivate ListCtrl

UI -> UI: Render danh sách card BĐS kèm huy hiệu Tích xanh & VIP
UI --> Guest: Hiển thị kết quả tìm kiếm trực quan
@enduml''',

    # 4.6 Sequence Diagram: Lead CRM
    "sd_lead_schedule": '''@startuml
skinparam backgroundColor #FFFFFF
skinparam defaultFontName Arial
skinparam roundcorner 8
skinparam shadowing false

actor "Khách mua (Buyer)" as Buyer
actor "Chủ nhà (Seller)" as Seller
participant "Frontend UI" as UI
participant "LeadsController" as LeadCtrl
database "AppDbContext" as DB

== Gửi yêu cầu đặt lịch xem nhà ==
Buyer -> UI: Nhập form hẹn xem nhà lúc 9h30 sáng Thứ 7
UI -> LeadCtrl: POST /api/leads { listingId, customerName, customerPhone, notes }
activate LeadCtrl
LeadCtrl -> DB: Tìm OwnerId từ ListingId
LeadCtrl -> DB: Tạo bản ghi Lead (Status = 'NEW', OwnerId = SellerId)
LeadCtrl -> DB: SaveChangesAsync()
LeadCtrl --> UI: 201 Created { leadId, status: "NEW" }
deactivate LeadCtrl
UI --> Buyer: "Đã gửi lịch hẹn tới chủ nhà thành công!"

== Chủ nhà phản hồi trực tiếp qua CRM Mini ==
Seller -> UI: Vào hồ sơ cá nhân -> Tab "CRM Mini"
UI -> LeadCtrl: GET /api/leads/my-leads
LeadCtrl -> DB: Leads.Where(OwnerId == SellerId)
DB --> LeadCtrl: Danh sách Lead mới
LeadCtrl --> UI: 200 OK [ danh sách leads ]

Seller -> UI: Nhập tin nhắn phản hồi: "Chào bạn, sáng T7 mình đón tại sảnh nhé"
UI -> LeadCtrl: PUT /api/leads/{id}/respond { responseMessage: "...", status: "VIEWING" }
activate LeadCtrl
LeadCtrl -> DB: Cập nhật Lead (ResponseMessage, RespondedAt, Status = 'VIEWING')
LeadCtrl -> DB: SaveChangesAsync()
LeadCtrl --> UI: 200 OK { success: true }
deactivate LeadCtrl

== Khách mua nhận phản hồi ==
Buyer -> UI: Mở tab "Yêu cầu đã gửi"
UI -> LeadCtrl: GET /api/leads/my-sent-requests
LeadCtrl -> DB: Leads.Where(CustomerPhone == BuyerPhone)
DB --> LeadCtrl: Danh sách yêu cầu kèm lời nhắn phản hồi
LeadCtrl --> UI: 200 OK [ danh sách kèm phản hồi ]
UI --> Buyer: Hiển thị lời nhắn xác nhận lịch từ Chủ nhà
@enduml''',

    # 5.1 Class Diagram - Domain Entities
    "class_domain": '''@startuml
skinparam backgroundColor #FFFFFF
skinparam defaultFontName Arial
skinparam roundcorner 8
skinparam shadowing false

enum Role {
    Admin
    Buyer
    Tenant
    Seller
    Landlord
    Agent
    Broker
    Agency
}

enum PropertyType {
    Sale
    Rent
    House
    Apartment
    Villa
    Land
    Commercial
}

enum ListingStatus {
    Pending
    Approved
    Rejected
    Expired
    Hidden
}

enum LeadStatus {
    NEW
    CONTACTED
    VIEWING
    CONSULTING
    COMPLETED
    CANCELLED
}

class User {
    + int Id
    + string Email
    + string PasswordHash
    + string FullName
    + Role Role
    + bool IsActive
    + int RemainingPushes
    + string CurrentPackage
    + DateTime CreatedAt
    + bool IsVerified
    + string KycStatus
    + string Phone
    + bool PhoneVerified
    + string IdCardNumber
    + string IdCardFront
    + string IdCardBack
    + string TaxCode
    + string TaxType
    + string BrokerLicenseNumber
    + string BrokerLicenseImage
    + string PendingRoles
    + string KycRejectReason
}

class Listing {
    + int Id
    + string Title
    + string Description
    + PropertyType Type
    + decimal Price
    + string Address
    + string City
    + string District
    + double Area
    + int Bedrooms
    + int Bathrooms
    + string Direction
    + string ImageUrls
    + ListingStatus Status
    + int ViewCount
    + bool IsVip
    + bool IsVerified
    + DateTime PriorityTime
    + string RejectReason
    + int OwnerId
    + DateTime CreatedAt
    + DateTime UpdatedAt
    + User Owner
}

class Lead {
    + int Id
    + int ListingId
    + int OwnerId
    + string CustomerName
    + string CustomerPhone
    + string CustomerEmail
    + string Notes
    + LeadStatus Status
    + string ResponseMessage
    + DateTime RespondedAt
    + DateTime CreatedAt
    + Listing Listing
    + User Owner
}

class Report {
    + int Id
    + int ListingId
    + string Reason
    + string Details
    + string ReporterName
    + string ReporterPhone
    + string Status
    + DateTime CreatedAt
    + Listing Listing
}

class KycRequest {
    + int Id
    + int UserId
    + string FullName
    + string Phone
    + string IdCardNumber
    + string IdCardFront
    + string IdCardBack
    + string TaxCode
    + string TaxType
    + string RequestedRole
    + string BrokerLicenseNumber
    + string BrokerLicenseImage
    + string Status
    + string RejectReason
    + DateTime CreatedAt
    + DateTime ReviewedAt
    + int ReviewedBy
    + User User
}

User "1" *-- "0..*" Listing : sở hữu >
User "1" *-- "0..*" Lead : nhận khách >
Listing "1" *-- "0..*" Lead : phát sinh >
Listing "1" *-- "0..*" Report : bị khiếu nại >
User "1" *-- "0..*" KycRequest : nộp hồ sơ >

User --> Role
Listing --> PropertyType
Listing --> ListingStatus
Lead --> LeadStatus
@enduml''',

    # 5.2 Class Diagram - Controllers & Services
    "class_services_controllers": '''@startuml
skinparam backgroundColor #FFFFFF
skinparam defaultFontName Arial
skinparam roundcorner 8
skinparam shadowing false

class AppDbContext {
    + DbSet<User> Users
    + DbSet<Listing> Listings
    + DbSet<Lead> Leads
    + DbSet<Report> Reports
    + DbSet<KycRequest> KycRequests
    + OnModelCreating()
}

interface IUserService {
    + AuthenticateAsync(email, password)
    + RegisterAsync(dto)
    + GetByIdAsync(id)
    + UpdateProfileAsync(id, dto)
}

interface IListingService {
    + GetFilteredListingsAsync(filter)
    + CreateListingAsync(userId, dto)
    + PushListingAsync(userId, listingId)
    + ApproveListingAsync(adminId, listingId)
    + RejectListingAsync(adminId, listingId, reason)
}

class UserService implements IUserService {
    - AppDbContext _context
    - IConfiguration _config
}

class ListingService implements IListingService {
    - AppDbContext _context
}

class AuthController {
    - IUserService _userService
    + Login(LoginRequest)
    + Register(RegisterRequest)
    + SwitchRole(SwitchRoleRequest)
    + GetMyProfile()
}

class ListingsController {
    - AppDbContext _context
    + GetListings(params)
    + GetById(id)
    + Create(CreateListingDto)
    + Push(id)
    + MyListings()
    + Approve(id)
    + Reject(id, reason)
}

class KycController {
    - AppDbContext _context
    + SendOtp(phone)
    + SubmitKyc(KycSubmitDto)
    + GetMyStatus()
    + GetPendingList()
    + Approve(id)
    + Reject(id, reason)
}

class SubscriptionsController {
    - AppDbContext _context
    + GetPackages()
    + BuyPackage(BuyPackageRequest)
    + GetMyStatus()
    + GetAdminRevenue()
}

class LeadsController {
    - AppDbContext _context
    + CreateLead(CreateLeadDto)
    + GetMyLeads()
    + RespondLead(id, ResponseDto)
}

class ReportsController {
    - AppDbContext _context
    + CreateReport(ReportDto)
    + GetReports()
    + UpdateStatus(id, status)
}

AuthController --> IUserService
ListingsController --> AppDbContext
KycController --> AppDbContext
SubscriptionsController --> AppDbContext
LeadsController --> AppDbContext
ReportsController --> AppDbContext
UserService --> AppDbContext
ListingService --> AppDbContext
@enduml''',

    # 6.1 DFD Mức 0
    "dfd_level_0": '''@startuml
skinparam backgroundColor #FFFFFF
skinparam defaultFontName Arial
skinparam roundcorner 8
skinparam shadowing false

actor "Người mua / Người thuê\\n(Buyer / Tenant)" as Buyer
actor "Chủ nhà / Môi giới\\n(Seller / Agent)" as Seller
actor "Quản trị viên\\n(Admin)" as Admin
actor "Cổng thanh toán\\n(VNPay / MoMo)" as Pay
actor "Tổng đài SMS OTP" as SMS

rectangle "HỆ THỐNG SÀN GIAO DỊCH BẤT ĐỘNG SẢN\\n(HỆ THỐNG TRUNG TÂM MỨC 0)" as System

Buyer --> System : 1. Tiêu chí tìm kiếm & Lọc BĐS\\n2. Yêu cầu đặt lịch xem nhà\\n3. Báo cáo tin vi phạm
System --> Buyer : 1. Danh sách BĐS & Chi tiết tin\\n2. Phản hồi lịch hẹn từ chủ nhà

Seller --> System : 1. Hồ sơ xác minh KYC (CCCD, MST)\\n2. Thông tin tin đăng BĐS mới\\n3. Lệnh đẩy tin & Mua gói\\n4. Phản hồi lịch hẹn khách
System --> Seller : 1. Trạng thái duyệt KYC & Quyền đăng tin\\n2. Thông báo khách đặt lịch (CRM)\\n3. Số lượt đẩy tin còn lại

Admin --> System : 1. Lệnh duyệt / từ chối tin đăng\\n2. Phê duyệt hồ sơ KYC\\n3. Xử lý báo cáo vi phạm
System --> Admin : 1. Thống kê doanh thu & giao dịch\\n2. Báo cáo xu hướng thị trường BĐS

System --> Pay : Yêu cầu khởi tạo thanh toán gói
Pay --> System : Xác nhận kết quả thanh toán thành công

System --> SMS : Yêu cầu gửi mã OTP xác thực
SMS --> System : Trạng thái chuyển phát OTP
@enduml''',

    # 6.2 DFD Mức 1
    "dfd_level_1": '''@startuml
skinparam backgroundColor #FFFFFF
skinparam defaultFontName Arial
skinparam roundcorner 8
skinparam shadowing false

actor "Người dùng / Môi giới" as User
actor "Quản trị viên (Admin)" as Admin
actor "Cổng thanh toán" as Pay

database "D1: Bảng Users" as DB_User
database "D2: Bảng KycRequests" as DB_Kyc
database "D3: Bảng Listings" as DB_Listing
database "D4: Sổ cái Doanh thu & Giao dịch" as DB_Finance
database "D5: Bảng Leads (CRM)" as DB_Lead
database "D6: Bảng Reports (Vi phạm)" as DB_Report

rectangle "1.0 Quản lý Xác thực & Phân quyền" as P1
rectangle "2.0 Quản lý Xác minh Danh tính KYC" as P2
rectangle "3.0 Quản lý Tin đăng & Kiểm duyệt BĐS" as P3
rectangle "4.0 Quản lý Gói dịch vụ & Doanh thu" as P4
rectangle "5.0 Quản lý Khách hàng & CRM Lịch hẹn" as P5

User --> P1 : Đăng ký, đăng nhập, đổi vai trò
P1 <--> DB_User : Đọc/Ghi dữ liệu tài khoản & JWT

User --> P2 : Nộp OTP, CCCD 2 mặt, Mã số thuế
P2 --> DB_Kyc : Lưu hồ sơ PENDING
Admin --> P2 : Xem & Phê duyệt hồ sơ KYC
P2 --> DB_User : Cập nhật IsVerified = true

User --> P3 : Đăng tin mới & Đẩy tin top
P3 <--> DB_User : Kiểm tra rào chắn KYC & Lượt đẩy
P3 --> DB_Listing : Lưu tin đăng (Pending/Approved)
Admin --> P3 : Kiểm duyệt tin & Hạ tin vi phạm

User --> P4 : Mua gói hội viên & gói đẩy lẻ
P4 --> Pay : Xử lý giao dịch thanh toán
Pay --> P4 : Giao dịch thành công
P4 --> DB_User : Cộng RemainingPushes
P4 --> DB_Finance : Ghi sổ giao dịch doanh thu
Admin --> P4 : Tra cứu thống kê doanh thu

User --> P5 : Gửi lịch hẹn & Báo cáo vi phạm
P5 --> DB_Lead : Lưu lịch hẹn xem nhà
P5 --> DB_Report : Lưu phản ánh sai phạm tin đăng
User <--> P5 : Chủ nhà phản hồi lịch hẹn qua CRM
Admin --> P5 : Xử lý báo cáo vi phạm
@enduml'''
}

print(f"Tổng số sơ đồ cần render: {len(DIAGRAMS)}")
