-- ====================================================================
-- SCRIPT CẬP NHẬT DATABASE BẤT ĐỘNG SẢN (DÙNG ĐỂ UPDATE DATABASE ĐANG CÓ)
-- Chạy an toàn: Tự thêm các cột còn thiếu, tự tạo bảng mới nếu chưa có,
-- và nạp đầy đủ dữ liệu mẫu phong phú để Tìm kiếm & Lọc hoạt động hoàn hảo.
-- ====================================================================

IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = 'batdongsan')
BEGIN
    CREATE DATABASE batdongsan;
    PRINT N'>>> Đã tạo mới database batdongsan';
END
GO

USE batdongsan;
GO

-- 1. BẢNG USERS
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Users')
BEGIN
    CREATE TABLE Users (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Email NVARCHAR(100) NOT NULL UNIQUE,
        PasswordHash NVARCHAR(MAX) NOT NULL,
        FullName NVARCHAR(100) NOT NULL DEFAULT '',
        Role NVARCHAR(50) NOT NULL DEFAULT 'Buyer',
        IsActive BIT NOT NULL DEFAULT 1,
        CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE(),
        RemainingPushes INT NOT NULL DEFAULT 5,
        CurrentPackage NVARCHAR(100) NULL DEFAULT N'Thành viên thường',
        PackageExpiresAt DATETIME2 NULL,
        HasReceivedStarterPushes BIT NOT NULL DEFAULT 0,
        IsVerified BIT NOT NULL DEFAULT 0,
        KycStatus NVARCHAR(50) NOT NULL DEFAULT 'None',
        Phone NVARCHAR(50) NULL,
        PhoneVerified BIT NOT NULL DEFAULT 0,
        IdCardNumber NVARCHAR(50) NULL,
        IdCardFront NVARCHAR(MAX) NULL,
        IdCardBack NVARCHAR(MAX) NULL,
        TaxCode NVARCHAR(50) NULL,
        TaxType NVARCHAR(50) NULL,
        BrokerLicenseNumber NVARCHAR(100) NULL,
        BrokerLicenseImage NVARCHAR(MAX) NULL,
        PendingRoles NVARCHAR(100) NULL,
        KycRejectReason NVARCHAR(500) NULL,
        AvatarUrl NVARCHAR(1000) NULL,
        WalletBalance BIGINT NOT NULL DEFAULT 0,
        PromoBalance BIGINT NOT NULL DEFAULT 0,
        Bio NVARCHAR(1000) NULL,
        SocialLinks NVARCHAR(500) NULL,
        Gender NVARCHAR(30) NULL,
        Nationality NVARCHAR(100) NULL,
        Location NVARCHAR(200) NULL
    );
END
ELSE
BEGIN
    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'RemainingPushes')
        ALTER TABLE Users ADD RemainingPushes INT NOT NULL DEFAULT 5;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'CurrentPackage')
        ALTER TABLE Users ADD CurrentPackage NVARCHAR(100) NULL DEFAULT N'Thành viên thường';

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'PackageExpiresAt')
        ALTER TABLE Users ADD PackageExpiresAt DATETIME2 NULL;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'HasReceivedStarterPushes')
    BEGIN
        ALTER TABLE Users ADD HasReceivedStarterPushes BIT NOT NULL DEFAULT 0;
        EXEC('SET QUOTED_IDENTIFIER ON; UPDATE Users SET HasReceivedStarterPushes = 1 WHERE RemainingPushes > 0 OR Role LIKE ''%Seller%'' OR Role LIKE ''%Landlord%'' OR Role LIKE ''%Agent%'' OR Role LIKE ''%Broker%'';');
    END

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'IsVerified')
        ALTER TABLE Users ADD IsVerified BIT NOT NULL DEFAULT 0;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'KycStatus')
        ALTER TABLE Users ADD KycStatus NVARCHAR(50) NOT NULL DEFAULT 'None';

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'Phone')
        ALTER TABLE Users ADD Phone NVARCHAR(50) NULL;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'PhoneVerified')
        ALTER TABLE Users ADD PhoneVerified BIT NOT NULL DEFAULT 0;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'IdCardNumber')
        ALTER TABLE Users ADD IdCardNumber NVARCHAR(50) NULL;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'IdCardFront')
        ALTER TABLE Users ADD IdCardFront NVARCHAR(MAX) NULL;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'IdCardBack')
        ALTER TABLE Users ADD IdCardBack NVARCHAR(MAX) NULL;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'TaxCode')
        ALTER TABLE Users ADD TaxCode NVARCHAR(50) NULL;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'TaxType')
        ALTER TABLE Users ADD TaxType NVARCHAR(50) NULL;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'BrokerLicenseNumber')
        ALTER TABLE Users ADD BrokerLicenseNumber NVARCHAR(100) NULL;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'BrokerLicenseImage')
        ALTER TABLE Users ADD BrokerLicenseImage NVARCHAR(MAX) NULL;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'PendingRoles')
        ALTER TABLE Users ADD PendingRoles NVARCHAR(100) NULL;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'KycRejectReason')
        ALTER TABLE Users ADD KycRejectReason NVARCHAR(500) NULL;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'AvatarUrl')
        ALTER TABLE Users ADD AvatarUrl NVARCHAR(1000) NULL;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'WalletBalance')
        ALTER TABLE Users ADD WalletBalance BIGINT NOT NULL DEFAULT 0;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'PromoBalance')
        ALTER TABLE Users ADD PromoBalance BIGINT NOT NULL DEFAULT 0;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'Bio')
        ALTER TABLE Users ADD Bio NVARCHAR(1000) NULL;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'SocialLinks')
        ALTER TABLE Users ADD SocialLinks NVARCHAR(500) NULL;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'Gender')
        ALTER TABLE Users ADD Gender NVARCHAR(30) NULL;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'Nationality')
        ALTER TABLE Users ADD Nationality NVARCHAR(100) NULL;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'Location')
        ALTER TABLE Users ADD Location NVARCHAR(200) NULL;
END
GO

-- 2. BẢNG LISTINGS
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Listings')
BEGIN
    CREATE TABLE Listings (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Title NVARCHAR(200) NOT NULL,
        Description NVARCHAR(MAX) NOT NULL,
        Price DECIMAL(18,2) NOT NULL,
        Area FLOAT NOT NULL DEFAULT 0,
        Bedrooms INT NOT NULL DEFAULT 0,
        Bathrooms INT NOT NULL DEFAULT 0,
        Address NVARCHAR(250) NOT NULL,
        City NVARCHAR(100) NOT NULL,
        District NVARCHAR(100) NOT NULL,
        Direction NVARCHAR(50) NULL,
        Type NVARCHAR(50) NOT NULL DEFAULT 'Sale',
        Status NVARCHAR(50) NOT NULL DEFAULT 'Approved',
        OwnerId INT NOT NULL,
        CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE(),
        UpdatedAt DATETIME2 NULL,
        ImageUrls NVARCHAR(MAX) NULL,
        ViewCount INT NOT NULL DEFAULT 0,
        IsVip BIT NOT NULL DEFAULT 0,
        VipTier INT NOT NULL DEFAULT 0,
        VipExpiresAt DATETIME2 NULL,
        IsVerified BIT NOT NULL DEFAULT 1,
        PriorityTime DATETIME2 NULL,
        AutoPushEnabled BIT NOT NULL DEFAULT 0,
        AutoPushTimes NVARCHAR(100) NULL,
        AutoPushPerDay INT NOT NULL DEFAULT 1,
        AutoPushUseWallet BIT NOT NULL DEFAULT 0,
        LastAutoPushedAt DATETIME2 NULL,
        AutoPushCountToday INT NOT NULL DEFAULT 0,
        AutoPushDate DATETIME2 NULL,
        ScheduledAt DATETIME2 NULL,
        DisplayDays INT NOT NULL DEFAULT 15,
        ExpiresAt DATETIME2 NULL,
        RejectReason NVARCHAR(500) NULL,
        PropertyFingerprint NVARCHAR(64) NULL,
        CONSTRAINT FK_Listings_Users FOREIGN KEY (OwnerId) REFERENCES Users(Id) ON DELETE CASCADE
    );
END
ELSE
BEGIN
    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Listings') AND name = 'PropertyFingerprint')
        ALTER TABLE Listings ADD PropertyFingerprint NVARCHAR(64) NULL;

    IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Listings') AND name = 'UpdatedAt' AND is_nullable = 0)
        ALTER TABLE Listings ALTER COLUMN UpdatedAt DATETIME2 NULL;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Listings') AND name = 'Direction')
        ALTER TABLE Listings ADD Direction NVARCHAR(50) NULL;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Listings') AND name = 'ViewCount')
        ALTER TABLE Listings ADD ViewCount INT NOT NULL DEFAULT 0;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Listings') AND name = 'IsVip')
        ALTER TABLE Listings ADD IsVip BIT NOT NULL DEFAULT 0;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Listings') AND name = 'IsVerified')
        ALTER TABLE Listings ADD IsVerified BIT NOT NULL DEFAULT 1;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Listings') AND name = 'PriorityTime')
        ALTER TABLE Listings ADD PriorityTime DATETIME2 NULL;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Listings') AND name = 'ScheduledAt')
        ALTER TABLE Listings ADD ScheduledAt DATETIME2 NULL;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Listings') AND name = 'DisplayDays')
        ALTER TABLE Listings ADD DisplayDays INT NOT NULL DEFAULT 15;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Listings') AND name = 'ExpiresAt')
        ALTER TABLE Listings ADD ExpiresAt DATETIME2 NULL;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Listings') AND name = 'VipTier')
        ALTER TABLE Listings ADD VipTier INT NOT NULL DEFAULT 0;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Listings') AND name = 'VipExpiresAt')
        ALTER TABLE Listings ADD VipExpiresAt DATETIME2 NULL;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Listings') AND name = 'AutoPushEnabled')
        ALTER TABLE Listings ADD AutoPushEnabled BIT NOT NULL DEFAULT 0;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Listings') AND name = 'AutoPushTimes')
        ALTER TABLE Listings ADD AutoPushTimes NVARCHAR(100) NULL;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Listings') AND name = 'AutoPushPerDay')
        ALTER TABLE Listings ADD AutoPushPerDay INT NOT NULL DEFAULT 1;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Listings') AND name = 'AutoPushUseWallet')
        ALTER TABLE Listings ADD AutoPushUseWallet BIT NOT NULL DEFAULT 0;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Listings') AND name = 'LastAutoPushedAt')
        ALTER TABLE Listings ADD LastAutoPushedAt DATETIME2 NULL;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Listings') AND name = 'AutoPushCountToday')
        ALTER TABLE Listings ADD AutoPushCountToday INT NOT NULL DEFAULT 0;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Listings') AND name = 'AutoPushDate')
        ALTER TABLE Listings ADD AutoPushDate DATETIME2 NULL;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Listings') AND name = 'RejectReason')
        ALTER TABLE Listings ADD RejectReason NVARCHAR(500) NULL;
    ELSE IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Listings') AND name = 'RejectReason' AND is_nullable = 0)
        ALTER TABLE Listings ALTER COLUMN RejectReason NVARCHAR(500) NULL;

    -- Chuẩn hóa dữ liệu cũ không để NULL hoặc sai Status
    UPDATE Listings SET Status = 'Approved' WHERE Status = 'Active';
    UPDATE Listings SET Direction = N'Đông Nam' WHERE Direction IS NULL OR Direction = '';
    UPDATE Listings SET ViewCount = 0 WHERE ViewCount IS NULL;
    UPDATE Listings SET IsVip = 0 WHERE IsVip IS NULL;
    UPDATE Listings SET IsVerified = 1 WHERE IsVerified IS NULL;
    UPDATE Listings SET Area = 0 WHERE Area IS NULL;
    UPDATE Listings SET Bedrooms = 0 WHERE Bedrooms IS NULL;
    UPDATE Listings SET Bathrooms = 0 WHERE Bathrooms IS NULL;
    UPDATE Listings SET CreatedAt = GETDATE() WHERE CreatedAt IS NULL;
    UPDATE Listings SET UpdatedAt = GETDATE() WHERE UpdatedAt IS NULL;
    DELETE FROM Listings WHERE Title IN ('NTP', 'NTTT') OR Price < 1000000;
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID('Listings') AND name = 'IX_Listings_PropertyFingerprint')
BEGIN
    CREATE INDEX IX_Listings_PropertyFingerprint ON Listings(PropertyFingerprint);
END
GO

-- 3. BẢNG LEADS (CRM Khách hàng)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Leads')
BEGIN
    CREATE TABLE Leads (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        ListingId INT NOT NULL,
        OwnerId INT NOT NULL,
        CustomerName NVARCHAR(100) NOT NULL,
        CustomerPhone NVARCHAR(50) NOT NULL,
        CustomerEmail NVARCHAR(100) NULL,
        Notes NVARCHAR(4000) NULL,
        Status NVARCHAR(50) NOT NULL DEFAULT 'NEW',
        ResponseMessage NVARCHAR(4000) NULL,
        RespondedAt DATETIME2 NULL,
        CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE(),
        CONSTRAINT FK_Leads_Listings FOREIGN KEY (ListingId) REFERENCES Listings(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_Leads_Users FOREIGN KEY (OwnerId) REFERENCES Users(Id) ON DELETE NO ACTION
    );
END
ELSE
BEGIN
    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Leads') AND name = 'ResponseMessage')
        ALTER TABLE Leads ADD ResponseMessage NVARCHAR(4000) NULL;

    IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Leads') AND name = 'Notes' AND max_length > 0 AND max_length < 8000)
        ALTER TABLE Leads ALTER COLUMN Notes NVARCHAR(4000) NULL;

    IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Leads') AND name = 'ResponseMessage' AND max_length > 0 AND max_length < 8000)
        ALTER TABLE Leads ALTER COLUMN ResponseMessage NVARCHAR(4000) NULL;

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Leads') AND name = 'RespondedAt')
        ALTER TABLE Leads ADD RespondedAt DATETIME2 NULL;
END
GO

-- 4. BẢNG REPORTS (Báo cáo vi phạm)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Reports')
BEGIN
    CREATE TABLE Reports (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        ListingId INT NOT NULL,
        Reason NVARCHAR(200) NOT NULL,
        Details NVARCHAR(500) NULL,
        ReporterName NVARCHAR(100) NULL,
        ReporterPhone NVARCHAR(50) NULL,
        Status NVARCHAR(50) NOT NULL DEFAULT 'Pending',
        CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE(),
        CONSTRAINT FK_Reports_Listings FOREIGN KEY (ListingId) REFERENCES Listings(Id) ON DELETE NO ACTION
    );
END
GO

-- 5. BẢNG KYCREQUESTS (Hồ sơ xác minh danh tính & Quyền đăng tin)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'KycRequests')
BEGIN
    CREATE TABLE KycRequests (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        UserId INT NOT NULL,
        FullName NVARCHAR(100) NOT NULL,
        Phone NVARCHAR(50) NOT NULL,
        IdCardNumber NVARCHAR(50) NOT NULL,
        IdCardFront NVARCHAR(MAX) NOT NULL,
        IdCardBack NVARCHAR(MAX) NOT NULL,
        TaxCode NVARCHAR(50) NULL,
        TaxType NVARCHAR(50) NULL,
        RequestedRole NVARCHAR(100) NOT NULL,
        BrokerLicenseNumber NVARCHAR(100) NULL,
        BrokerLicenseImage NVARCHAR(MAX) NULL,
        Status NVARCHAR(50) NOT NULL DEFAULT 'PENDING',
        RejectReason NVARCHAR(500) NULL,
        CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE(),
        ReviewedAt DATETIME2 NULL,
        ReviewedBy INT NULL,
        CONSTRAINT FK_KycRequests_Users FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE
    );
END
GO

-- 5. ĐỒNG BỘ MẬT KHẨU '123456' VÀ CÁC TÀI KHOẢN MẪU ĐẦY ĐỦ CÁC GÓI
DECLARE @DefaultHash NVARCHAR(MAX) = '$2a$11$qNA0JOrSYqjFIXS/Z.kpjOSt./3QxrNL/BZHqEjK70cHOU/CDARY.';

-- Chỉ đồng bộ mật khẩu & trạng thái KYC mặc định cho các tài khoản demo mẫu (KHÔNG ghi đè tài khoản người dùng mới tự đăng ký)
UPDATE Users
SET PasswordHash = @DefaultHash
WHERE Email IN (
    'admin@batdongsan.vn', 'seller@batdongsan.vn', 'landlord@batdongsan.vn', 'agent@batdongsan.vn',
    'owner10@batdongsan.vn', 'weekend@batdongsan.vn', 'quick3@batdongsan.vn', 'single@batdongsan.vn',
    'buyer@batdongsan.vn', 'tenant@batdongsan.vn', 'nopush@batdongsan.vn',
    'kyc_pending1@batdongsan.vn', 'kyc_pending2@batdongsan.vn', 'kyc_rejected@batdongsan.vn'
);

UPDATE Users
SET IsVerified = 1, KycStatus = 'Approved'
WHERE Email IN (
    'admin@batdongsan.vn', 'seller@batdongsan.vn', 'landlord@batdongsan.vn', 'agent@batdongsan.vn',
    'owner10@batdongsan.vn', 'weekend@batdongsan.vn', 'quick3@batdongsan.vn', 'single@batdongsan.vn',
    'nopush@batdongsan.vn'
);

-- Tài khoản Quản trị & Hội viên tháng
IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'admin@batdongsan.vn')
    INSERT INTO Users (Email, PasswordHash, FullName, Role, IsActive, CreatedAt, RemainingPushes, CurrentPackage)
    VALUES ('admin@batdongsan.vn', @DefaultHash, N'Quản trị viên Hệ thống', 'Admin', 1, GETDATE(), 99, N'Hội viên Cao cấp');

IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'seller@batdongsan.vn')
    INSERT INTO Users (Email, PasswordHash, FullName, Role, IsActive, CreatedAt, RemainingPushes, CurrentPackage)
    VALUES ('seller@batdongsan.vn', @DefaultHash, N'Nguyễn Văn Bán (Chính chủ)', 'Seller', 1, GETDATE(), 10, N'Hội viên Tiêu chuẩn');

IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'landlord@batdongsan.vn')
    INSERT INTO Users (Email, PasswordHash, FullName, Role, IsActive, CreatedAt, RemainingPushes, CurrentPackage)
    VALUES ('landlord@batdongsan.vn', @DefaultHash, N'Trần Thị Cho Thuê', 'Landlord', 1, GETDATE(), 8, N'Hội viên Cơ bản');

IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'agent@batdongsan.vn')
    INSERT INTO Users (Email, PasswordHash, FullName, Role, IsActive, CreatedAt, RemainingPushes, CurrentPackage)
    VALUES ('agent@batdongsan.vn', @DefaultHash, N'Lê Hoàng Môi Giới BĐS', 'Agent', 1, GETDATE(), 25, N'Hội viên Cao cấp');

-- Tài khoản người dùng đã mua các gói đẩy tin lẻ
IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'owner10@batdongsan.vn')
    INSERT INTO Users (Email, PasswordHash, FullName, Role, IsActive, CreatedAt, RemainingPushes, CurrentPackage)
    VALUES ('owner10@batdongsan.vn', @DefaultHash, N'Vũ Đình Cường (Chủ biệt thự)', 'Seller', 1, DATEADD(DAY, -1, GETDATE()), 10, N'Gói Chính chủ 10 lượt (Vĩnh viễn)');

IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'weekend@batdongsan.vn')
    INSERT INTO Users (Email, PasswordHash, FullName, Role, IsActive, CreatedAt, RemainingPushes, CurrentPackage)
    VALUES ('weekend@batdongsan.vn', @DefaultHash, N'Phan Văn Nam (Chủ nhà)', 'Seller', 1, DATEADD(DAY, -2, GETDATE()), 4, N'Gói Cuối tuần vàng (4 lượt)');

IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'quick3@batdongsan.vn')
    INSERT INTO Users (Email, PasswordHash, FullName, Role, IsActive, CreatedAt, RemainingPushes, CurrentPackage)
    VALUES ('quick3@batdongsan.vn', @DefaultHash, N'Hoàng Thị Mai (Chủ căn hộ)', 'Seller', 1, DATEADD(DAY, -3, GETDATE()), 3, N'Combo Bán nhanh 3 lượt');

IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'single@batdongsan.vn')
    INSERT INTO Users (Email, PasswordHash, FullName, Role, IsActive, CreatedAt, RemainingPushes, CurrentPackage)
    VALUES ('single@batdongsan.vn', @DefaultHash, N'Đỗ Đức Toàn (Chính chủ)', 'Seller', 1, DATEADD(DAY, -4, GETDATE()), 1, N'Đẩy tin lẻ 1 lượt');

-- Tài khoản Người mua và Người thuê
IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'buyer@batdongsan.vn')
    INSERT INTO Users (Email, PasswordHash, FullName, Role, IsActive, CreatedAt, RemainingPushes, CurrentPackage)
    VALUES ('buyer@batdongsan.vn', @DefaultHash, N'Phạm Khách Mua', 'Buyer', 1, GETDATE(), 0, N'Thành viên thường');

IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'tenant@batdongsan.vn')
    INSERT INTO Users (Email, PasswordHash, FullName, Role, IsActive, CreatedAt, RemainingPushes, CurrentPackage)
    VALUES ('tenant@batdongsan.vn', @DefaultHash, N'Vũ Khách Thuê Nhà', 'Tenant', 1, GETDATE(), 0, N'Thành viên thường');
GO

-- 6. DỮ LIỆU BẤT ĐỘNG SẢN MẪU ĐA DẠNG TIÊU CHÍ VÀ ĐẦY ĐỦ NHIỀU ẢNH THỰC TẾ
DECLARE @SellerId INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'seller@batdongsan.vn');
DECLARE @LandlordId INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'landlord@batdongsan.vn');
DECLARE @AgentId INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'agent@batdongsan.vn');

IF @SellerId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Listings WHERE Title LIKE N'%Landmark 81%')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime)
    VALUES 
    (N'Bán Biệt thự Đơn lập Vinhomes Riverside Long Biên view hồ', 
     N'Biệt thự view hồ điều hòa, hoàn thiện full nội thất Ý cao cấp, sân vườn rộng thoáng, an ninh 24/7. Sổ đỏ chính chủ trao tay.',
     38500000000, 320, 5, 5, N'Đường Hoa Lan, KĐT Vinhomes Riverside', N'Hà Nội', N'Long Biên', N'Đông Nam', 'Sale', 'Approved', @SellerId, GETDATE(), GETDATE(),
     'https://images.unsplash.com/photo-1600596542815-ffad4c1539a9?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600607687939-ce8a6c25118c?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600566753376-12c8ab7fb75b?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600573472591-ee6b68d14c68?auto=format&fit=crop&w=1200&q=80', 
     125, 1, 1, DATEADD(DAY, 1, GETDATE())),

    (N'Bán Căn hộ 2PN Landmark 81 Vinhomes Central Park view sông', 
     N'Căn hộ tầng cao thoáng mát, view trực diện sông Sài Gòn và công viên 14ha. Đã có sổ hồng, tặng toàn bộ nội thất cao cấp.',
     6800000000, 78.5, 2, 2, N'208 Nguyễn Hữu Cảnh, Phường 22', N'Hồ Chí Minh', N'Bình Thạnh', N'Đông', 'Sale', 'Approved', @AgentId, GETDATE(), GETDATE(),
     'https://images.unsplash.com/photo-1545324418-cc1a3fa10c00?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1560448204-e02f11c3d0e2?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1522708323590-d24dbb6b0267?auto=format&fit=crop&w=1200&q=80', 
     145, 1, 1, DATEADD(DAY, 2, GETDATE())),

    -- Tin trùng lặp thực thể BĐS mẫu 1 (Chính chủ Seller cùng bán căn 2PN Landmark 81 với giá 6.75 tỷ)
    (N'Chính chủ cần bán gấp Căn hộ 2PN Landmark 81 Vinhomes Central Park',
     N'Gia đình cần tiền bán gấp căn 2PN Landmark 81, view sông Sài Gòn. Sổ hồng trao tay, tặng nội thất cao cấp.',
     6750000000, 78.5, 2, 2, N'208 Nguyễn Hữu Cảnh, Phường 22', N'Hồ Chí Minh', N'Bình Thạnh', N'Đông', 'Sale', 'Approved', @SellerId, GETDATE(), GETDATE(),
     'https://images.unsplash.com/photo-1545324418-cc1a3fa10c00?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?auto=format&fit=crop&w=1200&q=80',
     130, 0, 1, NULL),

    (N'Cho thuê Căn hộ Penthouse Duplex Thảo Điền Quận 2 view trọn thành phố', 
     N'Căn hộ cao cấp 3 phòng ngủ master, hồ bơi riêng trên tầng thượng, nội thất phong cách Châu Âu hiện đại.',
     45000000, 210, 3, 3, N'Đường Xuân Thủy, Phường Thảo Điền', N'Hồ Chí Minh', N'Quận 2', N'Nam', 'Rent', 'Approved', @LandlordId, GETDATE(), GETDATE(),
     'https://images.unsplash.com/photo-1512917774080-9991f1c4c750?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1512918728675-ed5a9ecdebfd?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1613490493576-7fde63acd811?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600607687920-4e2a09cf159d?auto=format&fit=crop&w=1200&q=80', 
     88, 1, 1, DATEADD(DAY, 1, GETDATE())),

    (N'Bán Nhà phố Mặt tiền Nguyễn Văn Linh Đà Nẵng tiện kinh doanh', 
     N'Vị trí đắc địa trung tâm thành phố Đà Nẵng, gần cầu Rồng. Diện tích đất 110m2, xây dựng 4 tầng kiên cố, đang cho ngân hàng thuê 50 tr/tháng.',
     16500000000, 110, 4, 4, N'Đường Nguyễn Văn Linh, Phường Nam Dương', N'Đà Nẵng', N'Hải Châu', N'Bắc', 'Sale', 'Approved', @AgentId, GETDATE(), GETDATE(),
     'https://images.unsplash.com/photo-1568605117036-5fe5e7bab0b7?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1580587771525-78b9dba3b914?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1513694203232-719a280e022f?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80', 
     73, 0, 1, NULL),

    (N'Cho thuê Nhà nguyên căn 3 tầng ngõ ô tô Cầu Giấy Hà Nội', 
     N'Nhà mới sửa đẹp, ngõ rộng ô tô đỗ cửa, thích hợp làm văn phòng công ty hoặc gia đình ở kết hợp kinh doanh online.',
     18000000, 65, 3, 3, N'Ngõ 165 Cầu Giấy, Phường Dịch Vọng', N'Hà Nội', N'Cầu Giấy', N'Tây Nam', 'Rent', 'Approved', @LandlordId, GETDATE(), GETDATE(),
     'https://images.unsplash.com/photo-1580587771525-78b9dba3b914?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1513694203232-719a280e022f?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1598928506311-c55ded91a20c?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1584622650111-993a426fbf0a?auto=format&fit=crop&w=1200&q=80', 
     56, 0, 1, NULL),

    (N'Bán Căn hộ Studio Vinhomes Smart City Tây Mỗ giá tốt', 
     N'Căn hộ Studio thiết kế thông minh, ban công thoáng mát, đầy đủ tiện ích biển hồ, vườn Nhật, trung tâm thương mại Vincom.',
     1350000000, 32, 1, 1, N'KĐT Vinhomes Smart City, Tây Mỗ', N'Hà Nội', N'Nam Từ Liêm', N'Tây', 'Sale', 'Approved', @SellerId, GETDATE(), GETDATE(),
     'https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1560448204-e02f11c3d0e2?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1522771739844-6a9f6d5f14af?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1484154218962-a197022b5858?auto=format&fit=crop&w=1200&q=80', 
     92, 0, 1, NULL),

    (N'Cho thuê Shophouse chân đế KĐT Ecopark Văn Giang', 
     N'Vị trí đắc địa ngay mặt đường trục chính Ecopark, dân cư đông đúc, vỉa hè rộng 8m thuận tiện mở cafe, nhà hàng, spa.',
     35000000, 120, 2, 2, N'Khu phố Thủy Nguyên, KĐT Ecopark', N'Hà Nội', N'Gia Lâm', N'Đông Bắc', 'Rent', 'Approved', @AgentId, GETDATE(), GETDATE(),
     'https://images.unsplash.com/photo-1555396273-367ea4eb4db5?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1497366216548-37526070297c?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1497215728101-856f4ea42174?auto=format&fit=crop&w=1200&q=80', 
     67, 0, 1, NULL),

    (N'Biệt thự Đảo Ecopark Grand The Island ven hồ sinh thái',
     N'Tuyệt tác biệt thự ven hồ sinh thái Ecopark Grand. Diện tích 300m2, thiết kế 3 tầng phong cách Châu Âu hiện đại, sân vườn riêng biệt, bể bơi vô cực ngắm hồ. Sổ đỏ lâu dài.',
     32000000000, 300, 5, 6, N'Khu đô thị Ecopark, Phụng Công', N'Hưng Yên', N'Văn Giang', N'Đông Nam', 'Sale', 'Approved', @SellerId, GETDATE(), GETDATE(),
     'https://images.unsplash.com/photo-1613490493576-7fde63acd811?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600607687939-ce8a6c25118c?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600566753376-12c8ab7fb75b?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80',
     185, 1, 1, DATEADD(DAY, 5, GETDATE())),

    (N'Căn hộ The Metropole Thủ Thiêm 2PN view trực diện sông Sài Gòn',
     N'Cần bán căn hộ cao cấp The Metropole Thủ Thiêm phân khu The Opera Residence. Tầng cao view Panorama trực diện sông Sài Gòn và Bitexco, nội thất bàn giao ngoại nhập cao cấp.',
     11500000000, 85, 2, 2, N'Khu đô thị mới Thủ Thiêm, An Khánh', N'Hồ Chí Minh', N'Thành phố Thủ Đức', N'Tây Nam', 'Sale', 'Approved', @AgentId, GETDATE(), GETDATE(),
     'https://images.unsplash.com/photo-1545324418-cc1a3fa10c00?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1512918728675-ed5a9ecdebfd?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1560448204-e02f11c3d0e2?auto=format&fit=crop&w=1200&q=80',
     142, 1, 1, DATEADD(DAY, 4, GETDATE())),

    (N'Nhà phố liền kề Gamuda Gardens Hoàng Mai đầy đủ nội thất gỗ lim',
     N'Nhà xây 4 tầng chắc chắn, diện tích đất 118m2, mặt tiền 5.5m. Đường trước nhà 13m ô tô tránh thoải mái, tiện ích club house, bể bơi Olympic, trường quốc tế SIS.',
     18500000000, 118, 4, 5, N'KĐT Gamuda Gardens, Yên Sở', N'Hà Nội', N'Hoàng Mai', N'Nam', 'Sale', 'Approved', @SellerId, GETDATE(), GETDATE(),
     'https://images.unsplash.com/photo-1580587771525-78b9dba3b914?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1513694203232-719a280e022f?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1598928506311-c55ded91a20c?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80',
     98, 0, 1, NULL),

    (N'Căn hộ Masteri Centre Point Vinhomes Grand Park công viên 36ha',
     N'Căn 2 phòng ngủ 72m2 tại Masteri Centre Point phân khu compound cao cấp nhất đại đô thị. View trọn đại công viên 36ha và biển hồ cát trắng. Sắp bàn giao nhận nhà ngay.',
     3850000000, 72, 2, 2, N'Khu đô thị Vinhomes Grand Park, Long Thạnh Mỹ', N'Hồ Chí Minh', N'Thành phố Thủ Đức', N'Đông', 'Sale', 'Approved', @AgentId, GETDATE(), GETDATE(),
     'https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1560448204-e02f11c3d0e2?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1522708323590-d24dbb6b0267?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1484154218962-a197022b5858?auto=format&fit=crop&w=1200&q=80',
     115, 0, 1, NULL),

    (N'Cho thuê Căn hộ Duplex DCapitale Trần Duy Hưng full nội thất Ý',
     N'Cho thuê căn Duplex thông tầng toà C6 DCapitale Trần Duy Hưng. Thiết kế sang trọng 3 phòng ngủ, kính Low-E full từ sàn tới trần, view hồ công viên Thanh Xuân. Phù hợp chuyên gia nước ngoài.',
     28000000, 120, 3, 3, N'119 Trần Duy Hưng, Trung Hòa', N'Hà Nội', N'Cầu Giấy', N'Đông Nam', 'Rent', 'Approved', @LandlordId, GETDATE(), GETDATE(),
     'https://images.unsplash.com/photo-1522708323590-d24dbb6b0267?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1560448204-e02f11c3d0e2?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1512918728675-ed5a9ecdebfd?auto=format&fit=crop&w=1200&q=80',
     89, 1, 1, DATEADD(DAY, 3, GETDATE())),

    -- Tin trùng lặp thực thể BĐS mẫu 2 (Môi giới Agent cùng đăng cho thuê căn Duplex DCapitale với giá 29.5 triệu)
    (N'Môi giới độc quyền Cho thuê Căn hộ Duplex DCapitale Trần Duy Hưng',
     N'Đại diện độc quyền cho thuê căn hộ Duplex sang trọng tại DCapitale Trần Duy Hưng, 120m2, 3 phòng ngủ master full đồ Ý.',
     29500000, 120, 3, 3, N'119 Trần Duy Hưng, Trung Hòa', N'Hà Nội', N'Cầu Giấy', N'Đông Nam', 'Rent', 'Approved', @AgentId, GETDATE(), GETDATE(),
     'https://images.unsplash.com/photo-1522708323590-d24dbb6b0267?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80',
     215, 1, 1, DATEADD(DAY, 4, GETDATE())),

    (N'Cho thuê Nhà xưởng / Kho bãi KCN VSIP 1 Thuận An PCCC chuẩn quốc tế',
     N'Cho thuê nhà xưởng tiêu chuẩn công nghiệp 1.500m2 tại KCN VSIP 1 Bình Dương. Trạm biến áp riêng 400kVA, trần cao 9m, sàn epoxy tải trọng 5 tấn/m2, hệ thống PCCC tự động nghiệm thu đầy đủ.',
     65000000, 1500, 0, 4, N'Đại lộ Hữu Nghị, KCN VSIP 1, An Phú', N'Bình Dương', N'Thuận An', N'Bắc', 'Rent', 'Approved', @LandlordId, GETDATE(), GETDATE(),
     'https://images.unsplash.com/photo-1586528116311-ad8dd3c8310d?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1587293852726-70cdb56c2866?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1504307651254-35680f356dfd?auto=format&fit=crop&w=1200&q=80',
     74, 0, 1, NULL);

    -- 6 TIN CHỜ KIỂM DUYỆT (PENDING) DÀNH CHO ADMIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime)
    VALUES 
    (N'Bán nhà riêng ngõ 3 tầng phố Thái Hà Đống Đa ngõ thông thoáng',
     N'Nhà xây khung cột bê tông 3 tầng kiên cố, ngõ 2.5m thông ra Hoàng Cầu, gần các trường đại học lớn. Sổ đỏ vuông vắn cất két sẵn sàng giao dịch.',
     6200000000, 45, 3, 3, N'Ngõ 117 Thái Hà, Trung Liệt', N'Hà Nội', N'Đống Đa', N'Đông', 'Sale', 'Pending', @SellerId, GETDATE(), GETDATE(),
     'https://images.unsplash.com/photo-1568605117036-5fe5e7bab0b7?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1512917774080-9991f1c4c750?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1580587771525-78b9dba3b914?auto=format&fit=crop&w=1200&q=80',
     0, 0, 1, NULL),

    (N'Căn hộ góc 3PN Sky Oasis Ecopark tầng trung ngắm trọn vịnh đảo',
     N'Cần bán căn hộ 3 phòng ngủ 2 WC toà S2 Sky Oasis Ecopark. Ban công Đông Nam mát mẻ quanh năm, view trực diện biệt thự đảo Marina và hồ Thiên Nga.',
     4100000000, 88, 3, 2, N'KĐT Ecopark, Phụng Công', N'Hưng Yên', N'Văn Giang', N'Đông Nam', 'Sale', 'Pending', @AgentId, GETDATE(), GETDATE(),
     'https://images.unsplash.com/photo-1545324418-cc1a3fa10c00?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1522708323590-d24dbb6b0267?auto=format&fit=crop&w=1200&q=80',
     0, 0, 1, NULL),

    (N'Bán đất nền dự án KĐT Sinh Thái Hòa Xuân Cẩm Lệ đường 7.5m',
     N'Lô đất đẹp đường 7.5m vỉa hè mỗi bên 4m, khu dân cư đông đúc trí thức cao. Gần cầu Hòa Xuân, cách siêu thị Metro chỉ 5 phút đi xe.',
     3450000000, 100, 0, 0, N'Đường Mẹ Thứ, KĐT Nam Hòa Xuân', N'Đà Nẵng', N'Cẩm Lệ', N'Nam', 'Sale', 'Pending', @SellerId, GETDATE(), GETDATE(),
     'https://images.unsplash.com/photo-1500382017468-9049fed747ef?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600607687939-ce8a6c25118c?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80',
     0, 0, 1, NULL),

    (N'Cho thuê Mặt bằng kinh doanh Phố Huế Hai Bà Trưng vị trí đắc địa',
     N'Mặt tiền 6m vỉa hè rộng 5m để được nhiều xe máy. Phù hợp làm showroom thời trang, nha khoa, văn phòng đại diện hoặc ngân hàng. Hợp đồng dài hạn.',
     45000000, 90, 1, 2, N'182 Phố Huế, Ngô Thì Nhậm', N'Hà Nội', N'Hai Bà Trưng', N'Tây', 'Rent', 'Pending', @LandlordId, GETDATE(), GETDATE(),
     'https://images.unsplash.com/photo-1555396273-367ea4eb4db5?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1497366216548-37526070297c?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1497215728101-856f4ea42174?auto=format&fit=crop&w=1200&q=80',
     0, 0, 1, NULL),

    (N'Bán căn hộ 1PN+1 Vinhomes Ocean Park Gia Lâm bao phí sang tên',
     N'Căn hộ 1 phòng ngủ cộng toà S2.05 Vinhomes Ocean Park. Đã có nội thất cơ bản liền tường, ban công Đông Bắc thoáng mát, gần trường học Vinschool.',
     2150000000, 48, 1, 1, N'KĐT Vinhomes Ocean Park, Đa Tốn', N'Hà Nội', N'Gia Lâm', N'Đông Bắc', 'Sale', 'Pending', @AgentId, GETDATE(), GETDATE(),
     'https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1560448204-e02f11c3d0e2?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1522771739844-6a9f6d5f14af?auto=format&fit=crop&w=1200&q=80',
     0, 0, 1, NULL),

    (N'Cho thuê Căn hộ Officetel Wilton Tower Bình Thạnh đầy đủ tiện ích',
     N'Cho thuê căn officetel vừa ở vừa làm văn phòng công ty. Diện tích 42m2 có sẵn máy lạnh, rèm cửa, bàn làm việc, bảo vệ 24/7 an ninh tuyệt đối.',
     13500000, 42, 1, 1, N'71/3 Nguyễn Văn Thương, Phường 25', N'Hồ Chí Minh', N'Bình Thạnh', N'Nam', 'Rent', 'Pending', @LandlordId, GETDATE(), GETDATE(),
     'https://images.unsplash.com/photo-1497366216548-37526070297c?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1522708323590-d24dbb6b0267?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80',
     0, 0, 1, NULL);
END

-- 4 CẶP BẤT ĐỘNG SẢN MẪU CÙNG PROPERTYFINGERPRINT VỪA ĐĂNG BÁN VỪA ĐĂNG CHO THUÊ (8 TIN MỚI)
IF @SellerId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Listings WHERE Title LIKE N'%Metropolis%')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint)
    VALUES 
    -- Cặp 1: Chung cư cao cấp Hà Nội - Vinhomes Metropolis Liễu Giai (115m2, 3PN)
    (N'Bán Căn hộ 3PN Vinhomes Metropolis Liễu Giai view trọn hồ Tây',
     N'Căn hộ cao cấp 3 phòng ngủ tại tòa M2 Vinhomes Metropolis Liễu Giai. Ban công hướng Đông Nam ngắm trọn Hồ Tây lộng gió, full nội thất nhập khẩu Châu Âu cao cấp. Sổ đỏ lâu dài, bàn giao ở ngay.',
     14500000000, 115, 3, 2, N'29 Liễu Giai, Phường Ngọc Khánh', N'Hà Nội', N'Ba Đình', N'Đông Nam', 'Sale', 'Approved', @SellerId, GETDATE(), GETDATE(),
     'https://images.unsplash.com/photo-1545324418-cc1a3fa10c00?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1560448204-e02f11c3d0e2?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1522708323590-d24dbb6b0267?auto=format&fit=crop&w=1200&q=80',
     210, 1, 1, DATEADD(DAY, 3, GETDATE()), 'a932cd33b5fd82976cdea465dd01346a5fca5c0f44b5ec3ed5f213d63e62ef07'),

    (N'Cho thuê Căn hộ 3PN Vinhomes Metropolis Liễu Giai full nội thất cao cấp',
     N'Cho thuê căn hộ cao cấp 3 phòng ngủ Vinhomes Metropolis 29 Liễu Giai. Nhà tầng cao view hồ Tây, đầy đủ nội thất sang trọng chỉ việc xách vali vào ở. Hỗ trợ khách nước ngoài hoặc gia đình thuê dài hạn.',
     38000000, 115, 3, 2, N'29 Liễu Giai, Phường Ngọc Khánh', N'Hà Nội', N'Ba Đình', N'Đông Nam', 'Rent', 'Approved', @LandlordId, GETDATE(), GETDATE(),
     'https://images.unsplash.com/photo-1545324418-cc1a3fa10c00?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1560448204-e02f11c3d0e2?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1522708323590-d24dbb6b0267?auto=format&fit=crop&w=1200&q=80',
     165, 0, 1, NULL, 'a932cd33b5fd82976cdea465dd01346a5fca5c0f44b5ec3ed5f213d63e62ef07'),

    -- Cặp 2: Nhà phố mặt tiền kèm dòng tiền TP.HCM - Hai Bà Trưng Quận 1 (95m2, 4PN)
    (N'Bán Nhà phố Mặt tiền Hai Bà Trưng Quận 1 vị trí kim cương sinh lời cao',
     N'Vị trí siêu đắc địa ngay trung tâm Quận 1, tuyến phố thời trang và ẩm thực sầm uất. Diện tích 95m2, kết cấu 1 trệt 3 lầu kiên cố, đang có hợp đồng thuê dài hạn tạo dòng tiền ổn định 85 triệu/tháng. Pháp lý sổ hồng chính chủ.',
     42000000000, 95, 4, 4, N'135 Hai Bà Trưng, Phường Bến Nghé', N'Hồ Chí Minh', N'Quận 1', N'Nam', 'Sale', 'Approved', @AgentId, GETDATE(), GETDATE(),
     'https://images.unsplash.com/photo-1568605117036-5fe5e7bab0b7?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1580587771525-78b9dba3b914?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1513694203232-719a280e022f?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80',
     280, 1, 1, DATEADD(DAY, 4, GETDATE()), '7ef39090bee5cd7d52b68ac89785e89b1bd0f6ae117b4b0f2343d9a32662ca66'),

    (N'Cho thuê Nhà phố Mặt tiền Hai Bà Trưng Quận 1 tiện làm Showroom văn phòng',
     N'Cho thuê nguyên căn nhà phố mặt tiền số 135 Hai Bà Trưng, P. Bến Nghé, Quận 1. Diện tích sàn 95m2 x 4 tầng, vỉa hè rộng 6m để xe thoải mái, thích hợp mở thẩm mỹ viện, ngân hàng, showroom thời trang, chuỗi F&B.',
     85000000, 95, 4, 4, N'135 Hai Bà Trưng, Phường Bến Nghé', N'Hồ Chí Minh', N'Quận 1', N'Nam', 'Rent', 'Approved', @LandlordId, GETDATE(), GETDATE(),
     'https://images.unsplash.com/photo-1568605117036-5fe5e7bab0b7?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1580587771525-78b9dba3b914?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1513694203232-719a280e022f?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80',
     195, 1, 1, DATEADD(DAY, 2, GETDATE()), '7ef39090bee5cd7d52b68ac89785e89b1bd0f6ae117b4b0f2343d9a32662ca66'),

    -- Cặp 3: Shophouse thương mại Đà Nẵng - Bạch Đằng Hải Châu (130m2, 4PN)
    (N'Bán Shophouse 4 tầng Mặt tiền Bạch Đằng Hải Châu view trực diện sông Hàn',
     N'Shophouse thương mại 4 tầng mặt tiền cung đường du lịch đắt giá nhất Đà Nẵng. View trực diện cầu Rồng và sông Hàn, vỉa hè đi bộ rộng rãi, thuận tiện kinh doanh nhà hàng, khách sạn boutique hoặc quán cà phê.',
     24000000000, 130, 4, 4, N'180 Bạch Đằng, Phường Hải Châu 1', N'Đà Nẵng', N'Hải Châu', N'Đông', 'Sale', 'Approved', @SellerId, GETDATE(), GETDATE(),
     'https://images.unsplash.com/photo-1512917774080-9991f1c4c750?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1512918728675-ed5a9ecdebfd?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1613490493576-7fde63acd811?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600607687920-4e2a09cf159d?auto=format&fit=crop&w=1200&q=80',
     175, 1, 1, DATEADD(DAY, 2, GETDATE()), '29f0126ca6bb6a167221a9c75450d5a55dd5c5f573b123b37d46a6d16ee98e2b'),

    (N'Cho thuê Shophouse 4 tầng đường Bạch Đằng Hải Châu Đà Nẵng view sông Hàn',
     N'Chính chủ cho thuê dài hạn shophouse 4 tầng mặt tiền đường Bạch Đằng, Hải Châu 1. Diện tích 130m2 x 4 tầng sàn thông suốt, hệ thống PCCC đạt chuẩn, vị trí cực đẹp để đặt trụ sở công ty hoặc kinh doanh dịch vụ du lịch.',
     55000000, 130, 4, 4, N'180 Bạch Đằng, Phường Hải Châu 1', N'Đà Nẵng', N'Hải Châu', N'Đông', 'Rent', 'Approved', @LandlordId, GETDATE(), GETDATE(),
     'https://images.unsplash.com/photo-1512917774080-9991f1c4c750?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1512918728675-ed5a9ecdebfd?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1613490493576-7fde63acd811?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600607687920-4e2a09cf159d?auto=format&fit=crop&w=1200&q=80',
     130, 0, 1, NULL, '29f0126ca6bb6a167221a9c75450d5a55dd5c5f573b123b37d46a6d16ee98e2b'),

    -- Cặp 4: Biệt thự nghỉ dưỡng / Đô thị Hưng Yên - San Hô Vinhomes Ocean Park 2 (160m2, 4PN)
    (N'Bán Biệt thự Song lập San Hô Vinhomes Ocean Park 2 gần biển tạo sóng',
     N'Biệt thự song lập phân khu San Hô đắt giá, cách công viên biển tạo sóng Royal Wave Park chỉ 100m. Diện tích 160m2 xây 4 tầng thô hoàn thiện mặt ngoài, không gian sân vườn thoáng mát, thích hợp nghỉ dưỡng cuối tuần hoặc kinh doanh homestay.',
     19800000000, 160, 4, 4, N'Phân khu San Hô, Vinhomes Ocean Park 2, Xã Nghĩa Trụ', N'Hưng Yên', N'Văn Giang', N'Đông Nam', 'Sale', 'Approved', @AgentId, GETDATE(), GETDATE(),
     'https://images.unsplash.com/photo-1600596542815-ffad4c1539a9?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600607687939-ce8a6c25118c?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600566753376-12c8ab7fb75b?auto=format&fit=crop&w=1200&q=80',
     190, 1, 1, DATEADD(DAY, 3, GETDATE()), '3573b512220120748bf06e31d6dd3eb06593acd189c0b10193d8b8352ec4e2a6'),

    (N'Cho thuê Biệt thự Song lập San Hô Vinhomes Ocean Park 2 làm văn phòng hoặc ở',
     N'Cho thuê căn biệt thự song lập phân khu San Hô KĐT Vinhomes Ocean Park 2. Diện tích đất 160m2, nhà mới tinh sạch sẽ, bảo vệ 24/7, xe ô tô đỗ cửa. Phù hợp làm văn phòng đại diện, trường mầm non hoặc gia đình chuyên gia ở.',
     32000000, 160, 4, 4, N'Phân khu San Hô, Vinhomes Ocean Park 2, Xã Nghĩa Trụ', N'Hưng Yên', N'Văn Giang', N'Đông Nam', 'Rent', 'Approved', @AgentId, GETDATE(), GETDATE(),
     'https://images.unsplash.com/photo-1600596542815-ffad4c1539a9?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600607687939-ce8a6c25118c?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600566753376-12c8ab7fb75b?auto=format&fit=crop&w=1200&q=80',
     140, 0, 1, NULL, '3573b512220120748bf06e31d6dd3eb06593acd189c0b10193d8b8352ec4e2a6');
END

-- ĐỒNG BỘ CẬP NHẬT NHIỀU ẢNH THỰC TẾ CHO CÁC TIN HIỆN CÓ
UPDATE Listings 
SET ImageUrls = 'https://images.unsplash.com/photo-1600596542815-ffad4c1539a9?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600607687939-ce8a6c25118c?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600566753376-12c8ab7fb75b?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600573472591-ee6b68d14c68?auto=format&fit=crop&w=1200&q=80'
WHERE Title LIKE N'%Riverside%';

UPDATE Listings 
SET ImageUrls = 'https://images.unsplash.com/photo-1545324418-cc1a3fa10c00?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1560448204-e02f11c3d0e2?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1522708323590-d24dbb6b0267?auto=format&fit=crop&w=1200&q=80'
WHERE Title LIKE N'%Landmark 81%';

UPDATE Listings 
SET ImageUrls = 'https://images.unsplash.com/photo-1512917774080-9991f1c4c750?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1512918728675-ed5a9ecdebfd?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1613490493576-7fde63acd811?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600607687920-4e2a09cf159d?auto=format&fit=crop&w=1200&q=80'
WHERE Title LIKE N'%Duplex Thảo Điền%';

UPDATE Listings 
SET ImageUrls = 'https://images.unsplash.com/photo-1568605117036-5fe5e7bab0b7?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1580587771525-78b9dba3b914?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1513694203232-719a280e022f?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80'
WHERE Title LIKE N'%Nguyễn Văn Linh%';

UPDATE Listings 
SET ImageUrls = 'https://images.unsplash.com/photo-1580587771525-78b9dba3b914?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1513694203232-719a280e022f?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1598928506311-c55ded91a20c?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1584622650111-993a426fbf0a?auto=format&fit=crop&w=1200&q=80'
WHERE Title LIKE N'%Cầu Giấy%';

UPDATE Listings 
SET ImageUrls = 'https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1560448204-e02f11c3d0e2?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1522771739844-6a9f6d5f14af?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1484154218962-a197022b5858?auto=format&fit=crop&w=1200&q=80'
WHERE Title LIKE N'%Smart City%';

UPDATE Listings 
SET ImageUrls = 'https://images.unsplash.com/photo-1555396273-367ea4eb4db5?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1497366216548-37526070297c?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1497215728101-856f4ea42174?auto=format&fit=crop&w=1200&q=80'
WHERE Title LIKE N'%Shophouse chân đế%';

-- CẬP NHẬT MÃ ĐỊNH DANH PROPERTYFINGERPRINT CHO CÁC TIN MẪU (ĐẶC BIỆT 2 CẶP TRÙNG LẶP ĐỂ TEST)
UPDATE Listings SET PropertyFingerprint = 'edc5a34ab1cb6eb2ebe864d17cc943ca057198656d22fb255ffa0c6735c1b425' WHERE Title LIKE N'%Landmark 81%' AND Area = 78.5;
UPDATE Listings SET PropertyFingerprint = 'd09b570d85b56103270d3ec6b5b1636dbb34f5ee28f59e73cc2634a08c33de89' WHERE Title LIKE N'%DCapitale%';
UPDATE Listings SET PropertyFingerprint = '7fe58d22d98218805c13c958b99bdb8f53c763c2bf5421a7fb0fa091dc7aec35' WHERE Title LIKE N'%Riverside%';
UPDATE Listings SET PropertyFingerprint = '24adb5c583077339edac393938bbd7671c0582472780b91fffd9268ab8f93cad' WHERE Title LIKE N'%Duplex Thảo Điền%';
UPDATE Listings SET PropertyFingerprint = 'cc89959a4b2a852e73ddbc56272a4d0c521470650db78a7f6a998de9d3cd9277' WHERE Title LIKE N'%Nguyễn Văn Linh%';
UPDATE Listings SET PropertyFingerprint = '6d9d5b8800bcb70fd0e727e71765e84ede9b28c693281689d1e8744f62ee0815' WHERE Title LIKE N'%Cầu Giấy%';
UPDATE Listings SET PropertyFingerprint = 'c39bf01061f352c54ae5c919e120b76fbb497f135f4ade2bb2aa6a4b5e108bb6' WHERE Title LIKE N'%Smart City%';
UPDATE Listings SET PropertyFingerprint = '7a9580c4e5ed7f571599ae4dd4d35fa4f948abd777ece07b6b2c44cf8de88b3c' WHERE Title LIKE N'%Shophouse chân đế%';
UPDATE Listings SET PropertyFingerprint = '095413c5fbdb6eb6ecaae3867d8e3a3e458bcbbd1e57e2653267acca20e5d58c' WHERE Title LIKE N'%Ecopark Grand%';
UPDATE Listings SET PropertyFingerprint = 'd4520f9ae85a9a1e5ee1a4de8457210d1296b462bacae1792792f362c74afde2' WHERE Title LIKE N'%The Metropole%';
UPDATE Listings SET PropertyFingerprint = 'e1a7ede873b149b386afb2e7bf99729f7944f494db64ec1f7344def40c360052' WHERE Title LIKE N'%Gamuda Gardens%';
UPDATE Listings SET PropertyFingerprint = '5fa5d56ad5eb5f92a4e1a9e7eb36f260ad55d75862b745331e5ec040ff84039f' WHERE Title LIKE N'%Masteri Centre Point%';
UPDATE Listings SET PropertyFingerprint = '78fce931ec6633b7e9a8e20c2495d09196a4712dfc07522f7962ff340ab962f9' WHERE Title LIKE N'%KCN VSIP 1%';
UPDATE Listings SET PropertyFingerprint = 'eada5e1e2f565424ab406ffc1a72aeeab7b11dc79038195f7841ff8d61112a84' WHERE Title LIKE N'%Thái Hà%';
UPDATE Listings SET PropertyFingerprint = '8abd035858f4442324f0ec7b99aec986930e0f0ca356283283fce83bf9254913' WHERE Title LIKE N'%Sky Oasis%';
UPDATE Listings SET PropertyFingerprint = '9272e693de9aa4bfe673ae719c1cb991dcf20e8b5c1c39d32fe65a24f5f82ac1' WHERE Title LIKE N'%Hòa Xuân%';
UPDATE Listings SET PropertyFingerprint = '24bd22db8b9f57b317f96a47e2f2859734415e094bd0538f1caee6f0accdc4bf' WHERE Title LIKE N'%Phố Huế%';
UPDATE Listings SET PropertyFingerprint = '55924c7023fa4aea6cf39ebce238d9dbb65105a98d8a8306356129bb2df8a329' WHERE Title LIKE N'%Ocean Park%';
UPDATE Listings SET PropertyFingerprint = '694b26a6e3fdbfcccc7be6a9c49bd61676563487443f773ba8f37b6ec9a39f80' WHERE Title LIKE N'%Wilton Tower%';

-- Cập nhật PropertyFingerprint cho 4 cặp BĐS mẫu vừa Bán vừa Cho thuê
UPDATE Listings SET PropertyFingerprint = 'a932cd33b5fd82976cdea465dd01346a5fca5c0f44b5ec3ed5f213d63e62ef07' WHERE Title LIKE N'%Metropolis%';
UPDATE Listings SET PropertyFingerprint = '7ef39090bee5cd7d52b68ac89785e89b1bd0f6ae117b4b0f2343d9a32662ca66' WHERE Title LIKE N'%Hai Bà Trưng%' AND City = N'Hồ Chí Minh';
UPDATE Listings SET PropertyFingerprint = '29f0126ca6bb6a167221a9c75450d5a55dd5c5f573b123b37d46a6d16ee98e2b' WHERE Title LIKE N'%Bạch Đằng%';
UPDATE Listings SET PropertyFingerprint = '3573b512220120748bf06e31d6dd3eb06593acd189c0b10193d8b8352ec4e2a6' WHERE Title LIKE N'%San Hô%';
GO

-- 7. DỮ LIỆU MẪU CHO LEADS (CRM KHÁCH HÀNG & LỊCH XEM NHÀ & PHẢN HỒI)
DECLARE @SaleListingId1 INT = (SELECT TOP 1 Id FROM Listings WHERE Status = 'Approved' AND Type = 'Sale' ORDER BY Id ASC);
DECLARE @SaleListingId2 INT = (SELECT TOP 1 Id FROM Listings WHERE Status = 'Approved' AND Type = 'Sale' ORDER BY Id DESC);
DECLARE @RentListingId1 INT = (SELECT TOP 1 Id FROM Listings WHERE Status = 'Approved' AND Type = 'Rent' ORDER BY Id ASC);
DECLARE @RentListingId2 INT = (SELECT TOP 1 Id FROM Listings WHERE Status = 'Approved' AND Type = 'Rent' ORDER BY Id DESC);
DECLARE @FirstListingId INT = COALESCE(@SaleListingId1, (SELECT TOP 1 Id FROM Listings WHERE Status = 'Approved' ORDER BY Id ASC));
DECLARE @SecondListingId INT = COALESCE(@RentListingId1, (SELECT TOP 1 Id FROM Listings WHERE Status = 'Approved' ORDER BY Id DESC));
DECLARE @SellerId INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'seller@batdongsan.vn');
DECLARE @LandlordId INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'landlord@batdongsan.vn');
DECLARE @AgentId INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'agent@batdongsan.vn');
IF @SaleListingId1 IS NOT NULL AND @RentListingId1 IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Leads)
BEGIN
    INSERT INTO Leads (ListingId, OwnerId, CustomerName, CustomerPhone, CustomerEmail, Notes, Status, ResponseMessage, RespondedAt, CreatedAt)
    VALUES 
    -- Dành cho Người bán (OwnerId = @SellerId - tin Bán)
    (@SaleListingId1, @SellerId, N'Nguyễn Văn Hùng', '0912888999', 'hung.nv@gmail.com', N'Tôi muốn hẹn xem thực tế biệt thự đảo Ecopark vào sáng thứ 7 tuần này lúc 9h30, gia đình có xe riêng qua xem.', 'NEW', NULL, NULL, GETDATE()),
    (@SaleListingId1, @SellerId, N'Trần Đình Trọng', '0977222333', 'trong.tran@vietcombank.com.vn', N'Tư vấn giúp tôi thủ tục vay ngân hàng 50% giá trị căn biệt thự này, gửi sổ đỏ qua Zalo trước giúp tôi.', 'CONSULTING', NULL, NULL, DATEADD(HOUR, -3, GETDATE())),

    -- Dành cho Chủ nhà cho thuê (OwnerId = @LandlordId - tin Cho thuê)
    (@RentListingId1, @LandlordId, N'Michael Brown', '0903111222', 'michael.brown@expats-vn.com', N'Hi, I am looking to rent this duplex penthouse for my family for 2 years starting next month. Can we view tomorrow?', 'NEW', NULL, NULL, DATEADD(HOUR, -6, GETDATE())),
    (@RentListingId1, @LandlordId, N'Đỗ Kim Ngân', '0988555666', 'kimngan.media@gmail.com', N'Tôi thuê nhà làm văn phòng công ty truyền thông (khoảng 8 người), chủ nhà có xuất hóa đơn VAT được không?', 'CONSULTING', NULL, NULL, DATEADD(DAY, -1, GETDATE())),

    -- Dành cho Môi giới (OwnerId = @AgentId - tin Bán)
    (@SaleListingId2, @AgentId, N'Phan Thanh Sơn', '0938444555', 'son.pt@novagroup.vn', N'Anh Sơn quan tâm căn hộ cao cấp 2PN, cần chốt sớm trước tết để làm nội thất đón năm mới.', 'NEW', NULL, NULL, DATEADD(DAY, -1, GETDATE())),
    (@SaleListingId2, @AgentId, N'Lê Hồng Nhung', '0969888777', 'nhung.lehong@gmail.com', N'Khách muốn đàm phán giá bớt lộc và thương lượng lại phí môi giới sang tên. Hẹn gặp tại sảnh toà nhà.', 'DEALT', NULL, NULL, DATEADD(DAY, -2, GETDATE())),

    -- Dành cho Người mua (buyer@batdongsan.vn) - CHỈ gắn với tin Bán (Sale)
    (@SaleListingId1, @SellerId, N'Phạm Khách Mua', '0988111222', 'buyer@batdongsan.vn', N'Tôi muốn hẹn xem thực tế biệt thự đảo Ecopark vào sáng thứ 7 tuần này lúc 9h30, gia đình có xe riêng qua xem.', 'VIEWING', N'Chào anh/chị, tôi là chủ nhà đã nhận được lịch hẹn. Sáng thứ 7 lúc 9h30 tôi sẽ đón gia đình anh/chị tại sảnh Clubhouse đảo Ecopark nhé!', DATEADD(HOUR, -2, GETDATE()), DATEADD(HOUR, -6, GETDATE())),
    (@SaleListingId2, @AgentId, N'Phạm Khách Mua', '0988111222', 'buyer@batdongsan.vn', N'Tư vấn giúp tôi thủ tục vay ngân hàng 50% giá trị căn hộ này và tiến độ thanh toán.', 'CONSULTING', N'Chào anh/chị, chuyên viên môi giới đã gửi bảng tính chi tiết lãi suất ngân hàng và hồ sơ pháp lý qua Zalo/Email cho anh/chị rồi nhé.', DATEADD(HOUR, -3, GETDATE()), DATEADD(HOUR, -8, GETDATE())),

    -- Dành cho Người thuê (tenant@batdongsan.vn) - CHỈ gắn với tin Cho thuê (Rent)
    (@RentListingId1, @LandlordId, N'Vũ Khách Thuê Nhà', '0903222333', 'tenant@batdongsan.vn', N'Gia đình tôi muốn thuê dài hạn 2 năm, chiều mai 14h có thể xem nhà được không?', 'VIEWING', N'Chủ nhà đồng ý lịch hẹn lúc 14h chiều mai. Lễ tân tòa nhà sẽ mở thang máy hỗ trợ bạn lên xem trực tiếp nhé.', DATEADD(HOUR, -1, GETDATE()), DATEADD(HOUR, -5, GETDATE())),
    (@RentListingId2, @LandlordId, N'Vũ Khách Thuê Nhà', '0903222333', 'tenant@batdongsan.vn', N'Bên mình thuê làm kho chứa linh kiện điện tử, chủ nhà có xuất hóa đơn VAT không?', 'CONSULTING', N'Xưởng tiêu chuẩn công nghiệp đầy đủ pháp lý, bên mình xuất hóa đơn VAT điện tử hàng tháng và ký hợp đồng công chứng.', DATEADD(HOUR, -2, GETDATE()), DATEADD(HOUR, -7, GETDATE()));
END

-- 8. DỮ LIỆU MẪU CHO REPORTS (BÁO CÁO VI PHẠM DÀNH CHO ADMIN)
IF @FirstListingId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Reports)
BEGIN
    INSERT INTO Reports (ListingId, Reason, Details, ReporterName, ReporterPhone, Status, CreatedAt)
    VALUES 
    (@FirstListingId, N'Sai lệch giá bán thực tế', N'Tôi có liên hệ người đăng nhưng báo giá thực tế chênh hơn 2 tỷ so với giá niêm yết trên web.', N'Hoàng Tuấn Anh', '0912345678', 'Pending', GETDATE()),
    (@SecondListingId, N'Hình ảnh không đúng thực tế', N'Hình ảnh đăng là căn góc toà The Landmark nhưng địa chỉ thực tế khi tới xem lại ở toà Park 2.', N'Trịnh Mai Phương', '0987654321', 'Pending', DATEADD(HOUR, -2, GETDATE())),
    (@FirstListingId, N'Bất động sản đã cho thuê nhưng không gỡ tin', N'Căn hộ đã có khách ký hợp đồng thuê tuần trước nhưng chủ vẫn để tin đăng gây nhầm lẫn.', N'Vũ Quang Huy', '0934567890', 'Pending', DATEADD(HOUR, -5, GETDATE())),
    (@SecondListingId, N'Địa chỉ bất động sản không chính xác', N'Số nhà trên đường bị ghi sai, thực tế căn nhà nằm sâu trong ngõ hẹp chứ không phải mặt tiền như miêu tả.', N'Lê Thị Bích', '0971239876', 'Pending', DATEADD(DAY, -1, GETDATE())),
    (@FirstListingId, N'Tin đăng trùng lặp nhiều lần', N'Tin bất động sản này bị người đăng gửi liên tục 3 lần trong ngày hôm qua làm loãng trang tìm kiếm.', N'Phạm Đình Trọng', '0908765432', 'Pending', DATEADD(DAY, -1, GETDATE())),
    (@SecondListingId, N'Thông tin pháp lý chưa rõ ràng', N'Người bán báo căn hộ đang tranh chấp hợp đồng mua bán với chủ đầu tư chưa giải quyết xong.', N'Đặng Thu Thảo', '0945671234', 'Pending', DATEADD(DAY, -2, GETDATE()));
END
GO

-- 9. DỮ LIỆU MẪU HỒ SƠ KYC CHỜ DUYỆT (PENDING) DÀNH CHO ADMIN
DECLARE @BuyerUser INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'buyer@batdongsan.vn');
DECLARE @TenantUser INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'tenant@batdongsan.vn');

IF @BuyerUser IS NOT NULL AND NOT EXISTS (SELECT 1 FROM KycRequests WHERE UserId = @BuyerUser)
BEGIN
    INSERT INTO KycRequests (UserId, FullName, Phone, IdCardNumber, IdCardFront, IdCardBack, TaxCode, TaxType, RequestedRole, BrokerLicenseNumber, BrokerLicenseImage, Status, CreatedAt)
    VALUES 
    (@BuyerUser, N'Nguyễn Văn Mua (Chính chủ đăng ký)', '0988111222', '001201008899', 
     'https://images.unsplash.com/photo-1544717305-2782549b5136?auto=format&fit=crop&w=600&q=80',
     'https://images.unsplash.com/photo-1544717305-2782549b5136?auto=format&fit=crop&w=600&q=80',
     '8401928374', N'Cá nhân', 'Seller', NULL, NULL, 'PENDING', GETDATE());

    UPDATE Users SET KycStatus = 'Pending', PendingRoles = 'Seller', Phone = '0988111222', PhoneVerified = 1,
                     IdCardNumber = '001201008899', TaxCode = '8401928374', TaxType = N'Cá nhân'
    WHERE Id = @BuyerUser;
END

IF @TenantUser IS NOT NULL AND NOT EXISTS (SELECT 1 FROM KycRequests WHERE UserId = @TenantUser)
BEGIN
    INSERT INTO KycRequests (UserId, FullName, Phone, IdCardNumber, IdCardFront, IdCardBack, TaxCode, TaxType, RequestedRole, BrokerLicenseNumber, BrokerLicenseImage, Status, CreatedAt)
    VALUES 
    (@TenantUser, N'Vũ Khách Thuê (Đăng ký Môi giới)', '0903222333', '079201019988',
     'https://images.unsplash.com/photo-1507003211169-0a1dd7228f2d?auto=format&fit=crop&w=600&q=80',
     'https://images.unsplash.com/photo-1507003211169-0a1dd7228f2d?auto=format&fit=crop&w=600&q=80',
     '0312987654', N'Doanh nghiệp / Hộ kinh doanh', 'Agent', 
     N'BĐS-HN-2024-8899', 'https://images.unsplash.com/photo-1450133064473-71024230f91b?auto=format&fit=crop&w=600&q=80',
     'PENDING', DATEADD(HOUR, -2, GETDATE()));
END
GO

-- ====================================================================
-- TỰ ĐỘNG SỬA LỖI MÃ HÓA FONT TIẾNG VIỆT (NẾU CHẠY SQLCMD THIẾU CODEPAGE UTF-8)
-- ====================================================================
UPDATE Users SET FullName = N'Vũ Đình Cường (Chủ biệt thự)', CurrentPackage = N'Gói Chính chủ 10 lượt (Vĩnh viễn)' WHERE Email = 'owner10@batdongsan.vn';
UPDATE Users SET FullName = N'Phan Văn Nam (Chủ nhà)', CurrentPackage = N'Gói Cuối tuần vàng (4 lượt)' WHERE Email = 'weekend@batdongsan.vn';
UPDATE Users SET FullName = N'Hoàng Thái Mai (Chủ căn hộ)', CurrentPackage = N'Combo Bán nhanh 3 lượt' WHERE Email = 'quick3@batdongsan.vn';
UPDATE Users SET FullName = N'Đặng Quốc Toàn (Chính chủ)', CurrentPackage = N'Đẩy tin lẻ 1 lượt' WHERE Email = 'single@batdongsan.vn';
UPDATE Users SET FullName = N'Nguyễn Văn Bán (Chính chủ)', CurrentPackage = N'Hội viên Tiêu chuẩn' WHERE Email = 'seller@batdongsan.vn';
UPDATE Users SET FullName = N'Trần Thị Cho Thuê', CurrentPackage = N'Hội viên Cơ bản' WHERE Email = 'landlord@batdongsan.vn';
UPDATE Users SET FullName = N'Lê Hoàng Môi Giới BĐS', CurrentPackage = N'Hội viên Cao cấp' WHERE Email = 'agent@batdongsan.vn';
UPDATE Users SET FullName = N'Quản trị viên Hệ thống', CurrentPackage = N'Hội viên Cao cấp' WHERE Email = 'admin@batdongsan.vn';

-- Chuẩn hóa Hướng nhà trong bảng Listings
UPDATE Listings SET Direction = N'Đông Nam' WHERE Direction LIKE N'%ÄÃ´ng Nam%' OR Direction LIKE N'%?ng Nam%' OR Direction = 'Dong Nam';
UPDATE Listings SET Direction = N'Đông Bắc' WHERE Direction LIKE N'%ÄÃ´ng B%' OR Direction LIKE N'%?ng B%' OR Direction = 'Dong Bac';
UPDATE Listings SET Direction = N'Tây Nam' WHERE Direction LIKE N'%Tây Nam%' OR Direction LIKE N'%T?y Nam%' OR Direction = 'Tay Nam';
UPDATE Listings SET Direction = N'Tây Bắc' WHERE Direction LIKE N'%Tây B%' OR Direction LIKE N'%T?y B%' OR Direction = 'Tay Bac';
UPDATE Listings SET Direction = N'Đông' WHERE Direction LIKE N'%ÄÃ´ng%' AND Direction NOT LIKE N'%Nam%' AND Direction NOT LIKE N'%B%';
UPDATE Listings SET Direction = N'Tây' WHERE Direction LIKE N'%T?y%' AND Direction NOT LIKE N'%Nam%' AND Direction NOT LIKE N'%B%';
UPDATE Listings SET Direction = N'Nam' WHERE Direction = N'Nam';
UPDATE Listings SET Direction = N'Bắc' WHERE Direction LIKE N'%B?c%' OR Direction = 'Bac';
GO

-- ====================================================================
-- PHẦN BỔ SUNG 40 TIN ĐĂNG MẪU THỰC TẾ + LEADS + REPORTS CHO ĐỒ ÁN
-- ====================================================================
DECLARE @SellerId INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'seller@batdongsan.vn');
DECLARE @LandlordId INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'landlord@batdongsan.vn');
DECLARE @AgentId INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'agent@batdongsan.vn');
DECLARE @Owner10Id INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'owner10@batdongsan.vn');
DECLARE @BuyerId INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'buyer@batdongsan.vn');

-- Tin 1: Bán Nhà phố Mặt tiền Phố Huế Hoàn Kiếm v (Sale - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Bán Nhà phố Mặt tiền Phố Huế Hoàn Kiếm vị trí kim cương kinh doanh đỉnh')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Bán Nhà phố Mặt tiền Phố Huế Hoàn Kiếm vị trí kim cương kinh doanh đỉnh',
            N'Nhà mặt phố Phố Huế, Hoàn Kiếm. Vị trí vàng kinh doanh thời trang, spa, ngân hàng. Mặt tiền 5.2m nở hậu tài lộc, vỉa hè rộng 4m, giao thông tấp nập ngày đêm. Sổ đỏ chính chủ giao dịch ngay.',
            8200000000, 85, 4, 4,
            N'Số 68 Phố Huế, Phường Hàng Bài', N'Hà Nội', N'Hoàn Kiếm', N'Đông Nam',
            'Sale', 'Approved', @SellerId,
            DATEADD(HOUR, -3, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1570129477492-45c003edd2be?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1568605117036-5fe5e7bab0b7?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1580587771525-78b9dba3b914?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600566753190-17f0baa2a6c3?auto=format&fit=crop&w=1200&q=80',
            420, 1, 1, DATEADD(DAY, 5, GETDATE()),
            '6dbbe7843761c9c57e9ac79dc5fd3998beb42b8eb7775005f506ed14fc0e5914', NULL);
END

-- Tin 2: Độc quyền Bán Nhà mặt phố Phố Huế Hoàn K (Sale - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Độc quyền Bán Nhà mặt phố Phố Huế Hoàn Kiếm nở hậu tài lộc dòng tiền cao')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Độc quyền Bán Nhà mặt phố Phố Huế Hoàn Kiếm nở hậu tài lộc dòng tiền cao',
            N'Môi giới độc quyền chào bán nhà mặt tiền Phố Huế quận Hoàn Kiếm. Diện tích đất 85m2 xây 5 tầng kiên cố, thang máy nhập khẩu, đang có hợp đồng thuê tầng 1-2 giá cao. Cam kết giá tốt nhất khu vực.',
            8500000000, 85, 4, 4,
            N'Số 68 Phố Huế, Phường Hàng Bài', N'Hà Nội', N'Hoàn Kiếm', N'Đông Nam',
            'Sale', 'Approved', @AgentId,
            DATEADD(HOUR, -6, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1570129477492-45c003edd2be?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1568605117036-5fe5e7bab0b7?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1580587771525-78b9dba3b914?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600566753190-17f0baa2a6c3?auto=format&fit=crop&w=1200&q=80',
            280, 0, 1, NULL,
            '6dbbe7843761c9c57e9ac79dc5fd3998beb42b8eb7775005f506ed14fc0e5914', NULL);
END

-- Tin 3: Chính chủ gửi Bán gấp Nhà phố 68 Phố Huế (Sale - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Chính chủ gửi Bán gấp Nhà phố 68 Phố Huế kinh doanh sầm uất giá thương lượng')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Chính chủ gửi Bán gấp Nhà phố 68 Phố Huế kinh doanh sầm uất giá thương lượng',
            N'Cần thu hồi vốn sản xuất cuối năm, gửi bán gấp căn nhà phố 68 Phố Huế. Nhà khung bê tông chắc chắn, 4 phòng ngủ khép kín, tầng 1 thông sàn kinh doanh. Chủ nhà thiện chí thương lượng sâu cho khách thanh toán nhanh.',
            8350000000, 85, 4, 4,
            N'Số 68 Phố Huế, Phường Hàng Bài', N'Hà Nội', N'Hoàn Kiếm', N'Đông Nam',
            'Sale', 'Approved', @Owner10Id,
            DATEADD(HOUR, -9, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1570129477492-45c003edd2be?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1568605117036-5fe5e7bab0b7?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1580587771525-78b9dba3b914?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600566753190-17f0baa2a6c3?auto=format&fit=crop&w=1200&q=80',
            350, 1, 1, DATEADD(DAY, 2, GETDATE()),
            '6dbbe7843761c9c57e9ac79dc5fd3998beb42b8eb7775005f506ed14fc0e5914', NULL);
END

-- Tin 4: Bán Căn hộ 3PN góc toà S1 Vinhomes Smart (Sale - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Bán Căn hộ 3PN góc toà S1 Vinhomes Smart City Tây Mỗ ban công Đông Nam')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Bán Căn hộ 3PN góc toà S1 Vinhomes Smart City Tây Mỗ ban công Đông Nam',
            N'Căn góc 3 phòng ngủ 2 WC toà S1.05 KĐT Vinhomes Smart City. Nhà mới tinh đã trang bị đầy đủ nội thất cao cấp: điều hoà multi âm trần, sofa da, tủ bếp gỗ An Cường. Ban công Đông Nam ngắm trọn công viên trung tâm.',
            3400000000, 76, 3, 2,
            N'Phân khu Sapphire 1, KĐT Vinhomes Smart City', N'Hà Nội', N'Nam Từ Liêm', N'Đông Nam',
            'Sale', 'Approved', @SellerId,
            DATEADD(HOUR, -12, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1545324418-cc1a3fa10c00?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1560448204-e02f11c3d0e2?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1484154218962-a197022b5858?auto=format&fit=crop&w=1200&q=80',
            190, 0, 1, NULL,
            'bed500677d50eb9cb3dba9472f1cb25040ee2946f425d8fa88457776cf576cff', NULL);
END

-- Tin 5: Bán Đất nền phân lô KĐT Nam An Khánh Hoà (Sale - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Bán Đất nền phân lô KĐT Nam An Khánh Hoài Đức sổ đỏ trao tay')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Bán Đất nền phân lô KĐT Nam An Khánh Hoài Đức sổ đỏ trao tay',
            N'Lô đất nền vị trí đắc địa KĐT Nam An Khánh, gần hồ điều hoà và trục đường liên khu 8. Hạ tầng đồng bộ, đường trước nhà 13.5m ô tô tránh nhau thoải mái. Pháp lý sổ đỏ lâu dài sẵn sàng công chứng.',
            7500000000, 130, 0, 0,
            N'Khu đô thị Nam An Khánh, Xã An Khánh', N'Hà Nội', N'Hoài Đức', N'Đông Bắc',
            'Sale', 'Approved', @Owner10Id,
            DATEADD(HOUR, -15, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1500382017468-9049fed747ef?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1500534623283-312aade485b7?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1513836279014-a89f7a76ae86?auto=format&fit=crop&w=1200&q=80',
            145, 0, 1, NULL,
            '3287e08772cb233ba495517fbbfcc8cf5f68cbfc9da3dd680ffe10f521d95cf4', NULL);
END

-- Tin 6: Bán Biệt thự song lập Louis City Hoàng M (Sale - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Bán Biệt thự song lập Louis City Hoàng Mai kiến trúc Tân Cổ Điển Châu Âu')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Bán Biệt thự song lập Louis City Hoàng Mai kiến trúc Tân Cổ Điển Châu Âu',
            N'Biệt thự cao cấp phân khu đẹp nhất dự án Louis City Hoàng Mai. Thiết kế 4 tầng 1 tum phong cách Pháp sang trọng. Mặt tiền 10m, đường trước nhà 17m vỉa hè cây xanh mát rượi, an ninh khép kín 24/7.',
            28000000000, 200, 5, 5,
            N'Khu đô thị Louis City, Phường Hoàng Văn Thụ', N'Hà Nội', N'Hoàng Mai', N'Nam',
            'Sale', 'Approved', @AgentId,
            DATEADD(HOUR, -18, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1613490493576-7fde63acd811?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1512917774080-9991f1c4c750?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600596542815-ffad4c1539a9?auto=format&fit=crop&w=1200&q=80',
            510, 1, 1, DATEADD(DAY, 4, GETDATE()),
            '4d4fe63608f485384d9a989a42de4a51a548a771b51f7f7946092ad2bf18e17f', NULL);
END

-- Tin 7: Cho thuê Căn hộ Studio Vinhomes Ocean Pa (Rent - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Cho thuê Căn hộ Studio Vinhomes Ocean Park Gia Lâm đầy đủ đồ xinh xắn')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Cho thuê Căn hộ Studio Vinhomes Ocean Park Gia Lâm đầy đủ đồ xinh xắn',
            N'Cho thuê căn studio toà S2.01 Vinhomes Ocean Park. Nhà trang bị full nội thất cao cấp: giường tủ, bếp từ, máy giặt, tivi, tủ lạnh, chỉ việc xách vali vào ở. Miễn phí sử dụng bể bơi, sân tennis, xe buýt nội khu VinBus.',
            5500000, 33, 1, 1,
            N'Toà S2.01, Vinhomes Ocean Park, Đa Tốn', N'Hà Nội', N'Gia Lâm', N'Đông Bắc',
            'Rent', 'Approved', @LandlordId,
            DATEADD(HOUR, -21, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1536376072261-38c75010e6c9?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1505691938895-1758d7feb511?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1512915922686-57c11dde9b6b?auto=format&fit=crop&w=1200&q=80',
            220, 0, 1, NULL,
            'cff6e1423c072862f62682e2be30f43739241682615c42d9b5fe1325de31e0a3', NULL);
END

-- Tin 8: Cho thuê Nhà nguyên căn 4 tầng ngõ ô tô  (Rent - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Cho thuê Nhà nguyên căn 4 tầng ngõ ô tô tránh Ba Đình làm văn phòng')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Cho thuê Nhà nguyên căn 4 tầng ngõ ô tô tránh Ba Đình làm văn phòng',
            N'Cho thuê nhà riêng ngõ Thụy Khuê, Tây Hồ - Ba Đình. Thiết kế 4 tầng thông thoáng, diện tích sàn 65m2, đường ngõ rộng 6m ô tô đỗ cửa ngày đêm. Rất phù hợp mở văn phòng công ty, spa, lớp học hoặc ở kết hợp kinh doanh online.',
            25000000, 65, 4, 3,
            N'Số 15 Ngõ 378 Thụy Khuê, Bưởi', N'Hà Nội', N'Ba Đình', N'Bắc',
            'Rent', 'Approved', @LandlordId,
            DATEADD(HOUR, -24, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1570129477492-45c003edd2be?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1568605117036-5fe5e7bab0b7?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1580587771525-78b9dba3b914?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600566753190-17f0baa2a6c3?auto=format&fit=crop&w=1200&q=80',
            160, 0, 1, NULL,
            'a097b9fa4f83289644112df69fee36e8435a293cbde0bcd0d539ad81b06673ad', NULL);
END

-- Tin 9: Cho thuê Shophouse chân đế Times City Pa (Rent - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Cho thuê Shophouse chân đế Times City Park Hill Minh Khai kinh doanh sầm uất')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Cho thuê Shophouse chân đế Times City Park Hill Minh Khai kinh doanh sầm uất',
            N'Vị trí đắc địa ngay mặt sảnh toà Park 1 Times City, cư dân đi lại đông đúc. Diện tích 88m2 tầng trệt trần cao 6m có thể làm gác lửng. Thích hợp mở siêu thị mini, cafe, nhà thuốc, trung tâm ngoại ngữ.',
            45000000, 88, 2, 2,
            N'Tòa Park 1, KĐT Times City, 458 Minh Khai', N'Hà Nội', N'Hai Bà Trưng', N'Tây Nam',
            'Rent', 'Approved', @AgentId,
            DATEADD(HOUR, -27, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1600607687939-ce8a6c25118c?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600566753376-12c8ab7fb75b?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600585154526-990dced4db0d?auto=format&fit=crop&w=1200&q=80',
            380, 1, 1, DATEADD(DAY, 3, GETDATE()),
            '0377bba81c699a147ba915caa6177f54b9a9df1b2b9d8bce2bb9bf66d668537c', NULL);
END

-- Tin 10: Cho thuê Căn hộ 2PN The Matrix One Mễ Tr (Rent - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Cho thuê Căn hộ 2PN The Matrix One Mễ Trì full nội thất cao cấp view công viên')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Cho thuê Căn hộ 2PN The Matrix One Mễ Trì full nội thất cao cấp view công viên',
            N'Căn hộ 2 phòng ngủ 2 phòng tắm tầng trung dự án The Matrix One. Nội thất nhập khẩu hoàn toàn từ Đức, thiết bị vệ sinh Kohler, kính Low-E chạm sàn cách âm cách nhiệt. Tiện ích chuẩn 5 sao quốc tế.',
            19000000, 86, 2, 2,
            N'Đường Lê Quang Đạo, Phường Mễ Trì', N'Hà Nội', N'Nam Từ Liêm', N'Đông',
            'Rent', 'Approved', @Owner10Id,
            DATEADD(HOUR, -30, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1545324418-cc1a3fa10c00?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1560448204-e02f11c3d0e2?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1484154218962-a197022b5858?auto=format&fit=crop&w=1200&q=80',
            240, 0, 1, NULL,
            '88efc97e51d5bad9d0bdea8a30608ad0ebcb8fc98e1e5db90f149fd90b77d211', NULL);
END

-- Tin 11: Cho thuê Căn hộ 2PN Landmark 4 Vinhomes  (Rent - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Cho thuê Căn hộ 2PN Landmark 4 Vinhomes Central Park view sông cực đẹp')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Cho thuê Căn hộ 2PN Landmark 4 Vinhomes Central Park view sông cực đẹp',
            N'Cho thuê căn 2 phòng ngủ tầng cao tháp Landmark 4 Vinhomes Central Park. View trực diện sông Sài Gòn và công viên 14ha lộng gió. Nội thất đầy đủ chỉ cần xách vali vào ở. Hỗ trợ đăng ký tạm trú cho khách nước ngoài.',
            18000000, 78, 2, 2,
            N'Tháp Landmark 4, Vinhomes Central Park, 208 Nguyễn Hữu Cảnh', N'Hồ Chí Minh', N'Bình Thạnh', N'Đông Nam',
            'Rent', 'Approved', @LandlordId,
            DATEADD(HOUR, -33, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1522708323590-d24dbb6b0267?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1502005229762-ae1b46000e0b?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1493809842364-78817add7ffb?auto=format&fit=crop&w=1200&q=80',
            460, 1, 1, DATEADD(DAY, 6, GETDATE()),
            'feff82df47774932c13f79416088d6ab4b2bf050aab0a0e846e99a7565b2f6e2', NULL);
END

-- Tin 12: Căn hộ 2PN Landmark 4 Vinhomes Central P (Rent - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Căn hộ 2PN Landmark 4 Vinhomes Central Park tầng trung full nội thất xịn')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Căn hộ 2PN Landmark 4 Vinhomes Central Park tầng trung full nội thất xịn',
            N'Môi giới quản lý giỏ hàng cho thuê Vinhomes Central Park toà L4. Căn hộ 2 phòng ngủ, ban công rộng view thoáng không bị chắn. Giá thuê đã bao gồm phí quản lý, hợp đồng linh hoạt 6 tháng - 1 năm.',
            19500000, 78, 2, 2,
            N'Tháp Landmark 4, Vinhomes Central Park, 208 Nguyễn Hữu Cảnh', N'Hồ Chí Minh', N'Bình Thạnh', N'Đông Nam',
            'Rent', 'Approved', @AgentId,
            DATEADD(HOUR, -36, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1522708323590-d24dbb6b0267?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1502005229762-ae1b46000e0b?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1493809842364-78817add7ffb?auto=format&fit=crop&w=1200&q=80',
            310, 0, 1, NULL,
            'feff82df47774932c13f79416088d6ab4b2bf050aab0a0e846e99a7565b2f6e2', NULL);
END

-- Tin 13: Cho thuê Căn hộ Studio Vinhomes Grand Pa (Rent - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Cho thuê Căn hộ Studio Vinhomes Grand Park Quận 9 nội thất cơ bản giá rẻ')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Cho thuê Căn hộ Studio Vinhomes Grand Park Quận 9 nội thất cơ bản giá rẻ',
            N'Cho thuê căn studio phân khu The Origami Vinhomes Grand Park TP Thủ Đức. Thiết kế mở hiện đại, view nội khu vườn Nhật và hồ cá Koi thanh bình. Tiện ích công viên ánh sáng 36ha, TTTM Vincom Mega Mall.',
            6000000, 30, 1, 1,
            N'Phân khu The Origami, Vinhomes Grand Park', N'Hồ Chí Minh', N'Thành phố Thủ Đức', N'Đông Bắc',
            'Rent', 'Approved', @LandlordId,
            DATEADD(HOUR, -39, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1536376072261-38c75010e6c9?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1505691938895-1758d7feb511?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1512915922686-57c11dde9b6b?auto=format&fit=crop&w=1200&q=80',
            175, 0, 1, NULL,
            '909f2bec98bdc5e9814ca858577cde1106c866542b2d07821427be5ceffaf4b4', NULL);
END

-- Tin 14: Cho thuê Shophouse Lakeview City Đỗ Xuân (Rent - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Cho thuê Shophouse Lakeview City Đỗ Xuân Hợp An Phú Q2 kinh doanh đỉnh')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Cho thuê Shophouse Lakeview City Đỗ Xuân Hợp An Phú Q2 kinh doanh đỉnh',
            N'Cho thuê nhà phố shophouse khu đô thị Lakeview City An Phú. Diện tích đất 5x20m, xây 1 trệt 3 lầu hoàn thiện cao cấp. Nằm ngay trục đường Song Hành cao tốc, mặt tiền cực sáng thuận tiện làm showroom, văn phòng đại diện.',
            38000000, 105, 3, 4,
            N'Đường Song Hành, KĐT Lakeview City, An Phú', N'Hồ Chí Minh', N'Thành phố Thủ Đức', N'Tây Nam',
            'Rent', 'Approved', @AgentId,
            DATEADD(HOUR, -42, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1600607687939-ce8a6c25118c?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600566753376-12c8ab7fb75b?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600585154526-990dced4db0d?auto=format&fit=crop&w=1200&q=80',
            215, 0, 1, NULL,
            '2e4c41a30dd8fe30239629921d5d70241bca7a0b726a055d4f49b8563d96a108', NULL);
END

-- Tin 15: Cho thuê Biệt thự Thảo Điền Quận 2 hồ bơ (Rent - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Cho thuê Biệt thự Thảo Điền Quận 2 hồ bơi sân vườn riêng phong cách Âu')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Cho thuê Biệt thự Thảo Điền Quận 2 hồ bơi sân vườn riêng phong cách Âu',
            N'Cho thuê biệt thự đơn lập cao cấp tại Thảo Điền Quận 2. Diện tích khuôn viên 350m2 có hồ bơi riêng, sân vườn nhiệt đới xanh mát. Nội thất chuẩn châu Âu sang trọng, khu compound an ninh tuyệt đối gần trường quốc tế BIS.',
            85000000, 350, 5, 6,
            N'Đường Nguyễn Văn Hưởng, Phường Thảo Điền', N'Hồ Chí Minh', N'Thành phố Thủ Đức', N'Đông Nam',
            'Rent', 'Approved', @Owner10Id,
            DATEADD(HOUR, -45, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1613490493576-7fde63acd811?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1512917774080-9991f1c4c750?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600596542815-ffad4c1539a9?auto=format&fit=crop&w=1200&q=80',
            620, 1, 1, DATEADD(DAY, 7, GETDATE()),
            '91919942d17158d42c40f8e79aacb05e8c2cf813c173f32a5dcecf42e76d214d', NULL);
END

-- Tin 16: Cho thuê Kho xưởng 800m2 KCN Tân Bình ti (Rent - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Cho thuê Kho xưởng 800m2 KCN Tân Bình tiêu chuẩn PCCC tự động đường cont')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Cho thuê Kho xưởng 800m2 KCN Tân Bình tiêu chuẩn PCCC tự động đường cont',
            N'Cho thuê nhà xưởng tiêu chuẩn công nghiệp tại KCN Tân Bình. Diện tích mái che 800m2 cao 9m, sàn bê tông chịu lực 3 tấn/m2. Hệ thống PCCC tự động nghiệm thu, trạm biến áp 250kVA riêng biệt, xe container ra vào 24/24.',
            55000000, 800, 0, 2,
            N'Khu Công Nghiệp Tân Bình, Phường Tây Thạnh', N'Hồ Chí Minh', N'Tân Bình', N'Tây',
            'Rent', 'Approved', @LandlordId,
            DATEADD(HOUR, -48, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1586528116311-ad8dd3c8310d?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1587293852726-70cdb56c2866?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1581092160607-ee22621dd758?auto=format&fit=crop&w=1200&q=80',
            130, 0, 1, NULL,
            '311e29358cb530921ae970003600ae12a674a9767d2b2a79134002ddae11e244', NULL);
END

-- Tin 17: Cho thuê Căn hộ 1PN Sunrise City Quận 7  (Rent - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Cho thuê Căn hộ 1PN Sunrise City Quận 7 view hồ bơi tầng cao yên tĩnh')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Cho thuê Căn hộ 1PN Sunrise City Quận 7 view hồ bơi tầng cao yên tĩnh',
            N'Căn hộ 1 phòng ngủ tháp Central Sunrise City đối diện Lotte Mart Quận 7. Căn hộ tầng cao, ban công thoáng mát ngắm toàn cảnh hồ bơi chân mây. Đã trang bị full tiện nghi hiện đại, chỉ việc dọn vào ở.',
            13500000, 56, 1, 1,
            N'Số 23 Nguyễn Hữu Thọ, Phường Tân Hưng', N'Hồ Chí Minh', N'Quận 7', N'Nam',
            'Rent', 'Approved', @LandlordId,
            DATEADD(HOUR, -51, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1522708323590-d24dbb6b0267?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1502005229762-ae1b46000e0b?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1493809842364-78817add7ffb?auto=format&fit=crop&w=1200&q=80',
            180, 0, 1, NULL,
            'c8ec0a7c148ca7821611e40833161f7c089f45841edcea5336ffa795b2b691c6', NULL);
END

-- Tin 18: Bán Căn hộ 2PN Masteri Thảo Điền tháp T3 (Sale - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Bán Căn hộ 2PN Masteri Thảo Điền tháp T3 view xa lộ Hà Nội thoáng đãng')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Bán Căn hộ 2PN Masteri Thảo Điền tháp T3 view xa lộ Hà Nội thoáng đãng',
            N'Chính chủ cần bán gấp căn hộ 2 phòng ngủ 2 toilet toà T3 Masteri Thảo Điền. Nhà giữ gìn sạch sẽ, nội thất gỗ tự nhiên cao cấp. Kết nối trực tiếp ga metro An Phú tuyến Bến Thành - Suối Tiên. Sổ hồng vĩnh viễn.',
            5200000000, 71, 2, 2,
            N'Số 159 Xa Lộ Hà Nội, Thảo Điền', N'Hồ Chí Minh', N'Thành phố Thủ Đức', N'Đông Bắc',
            'Sale', 'Approved', @SellerId,
            DATEADD(HOUR, -54, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1545324418-cc1a3fa10c00?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1560448204-e02f11c3d0e2?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1484154218962-a197022b5858?auto=format&fit=crop&w=1200&q=80',
            290, 0, 1, NULL,
            '3b64e13bd665933717cd3510811b6d16bfe2d92ef9391f5b35932ff897652364', NULL);
END

-- Tin 19: Bán Nhà phố Mặt tiền đường Bạch Đằng Tân (Sale - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Bán Nhà phố Mặt tiền đường Bạch Đằng Tân Bình tiện mở công ty phòng khám')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Bán Nhà phố Mặt tiền đường Bạch Đằng Tân Bình tiện mở công ty phòng khám',
            N'Nhà mặt tiền đường Bạch Đằng Phường 2 Tân Bình ngay sát sân bay Tân Sơn Nhất. Diện tích 5x19m nở hậu 5.4m, xây dựng 1 trệt 4 lầu sân thượng. Khu kinh doanh sầm uất đa ngành nghề, dòng tiền cho thuê 50 triệu/tháng.',
            14800000000, 95, 4, 4,
            N'Số 112 Đường Bạch Đằng, Phường 2', N'Hồ Chí Minh', N'Tân Bình', N'Đông Bắc',
            'Sale', 'Approved', @AgentId,
            DATEADD(HOUR, -57, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1570129477492-45c003edd2be?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1568605117036-5fe5e7bab0b7?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1580587771525-78b9dba3b914?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600566753190-17f0baa2a6c3?auto=format&fit=crop&w=1200&q=80',
            340, 0, 1, NULL,
            '2f151aa6f4140df37299c795549f59a31fd1aec20c91af171fe7edf42e9d2e26', NULL);
END

-- Tin 20: Bán Biệt thự Lâu đài Chateau Phú Mỹ Hưng (Sale - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Bán Biệt thự Lâu đài Chateau Phú Mỹ Hưng Quận 7 view sông đẳng cấp thượng lưu')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Bán Biệt thự Lâu đài Chateau Phú Mỹ Hưng Quận 7 view sông đẳng cấp thượng lưu',
            N'Tuyệt phẩm dinh thự lâu đài Chateau Phú Mỹ Hưng ven sông cảnh quan. Diện tích đất 520m2, thiết kế cổ điển quý tộc với nội thất mạ vàng, hầm rượu và phòng chiếu phim gia đình. Cộng đồng cư dân tinh hoa bậc nhất Sài Gòn.',
            42000000000, 520, 6, 7,
            N'Khu biệt thự lâu đài Chateau, Phú Mỹ Hưng', N'Hồ Chí Minh', N'Quận 7', N'Đông Nam',
            'Sale', 'Approved', @Owner10Id,
            DATEADD(HOUR, -60, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1613490493576-7fde63acd811?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1512917774080-9991f1c4c750?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600596542815-ffad4c1539a9?auto=format&fit=crop&w=1200&q=80',
            580, 1, 1, DATEADD(DAY, 8, GETDATE()),
            'ffcf208c509396cea9c75eb5a69d1d52a0252cd89b6b5ad14134ec07ffdab30a', NULL);
END

-- Tin 21: Bán Căn hộ The Filmore Da Nang 2PN view  (Sale - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Bán Căn hộ The Filmore Da Nang 2PN view trực diện Cầu Rồng sông Hàn')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Bán Căn hộ The Filmore Da Nang 2PN view trực diện Cầu Rồng sông Hàn',
            N'Căn hộ cao cấp 2 phòng ngủ dự án The Filmore Đà Nẵng ngay mặt đường Bạch Đằng. Tầm view triệu đô trực diện Cầu Rồng phun lửa và sông Hàn thơ mộng. Ban công lồi độc bản, bàn giao nội thất hạng sang chuẩn quốc tế.',
            4800000000, 75, 2, 2,
            N'Dự án The Filmore Da Nang, Đường Bạch Đằng', N'Đà Nẵng', N'Hải Châu', N'Đông',
            'Sale', 'Approved', @SellerId,
            DATEADD(HOUR, -63, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1545324418-cc1a3fa10c00?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1560448204-e02f11c3d0e2?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1484154218962-a197022b5858?auto=format&fit=crop&w=1200&q=80',
            390, 1, 1, DATEADD(DAY, 4, GETDATE()),
            '065a37e1d8da71f5b6839c5c485612fbda0b8e915d90b6c75884e672595cc619', NULL);
END

-- Tin 22: Cho thuê Căn hộ The Filmore Da Nang 2PN  (Rent - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Cho thuê Căn hộ The Filmore Da Nang 2PN full nội thất cao cấp view sông Hàn')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Cho thuê Căn hộ The Filmore Da Nang 2PN full nội thất cao cấp view sông Hàn',
            N'Cho thuê căn hộ cao cấp 2 phòng ngủ The Filmore Da Nang. Căn góc tầng cao ngắm trọn vẹn màn trình diễn pháo hoa quốc tế DIFF. Đầy đủ trang thiết bị cao cấp, tiện ích hồ bơi vô cực nước ấm trên tầng thượng.',
            22000000, 75, 2, 2,
            N'Dự án The Filmore Da Nang, Đường Bạch Đằng', N'Đà Nẵng', N'Hải Châu', N'Đông',
            'Rent', 'Approved', @LandlordId,
            DATEADD(HOUR, -66, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1545324418-cc1a3fa10c00?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1560448204-e02f11c3d0e2?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1484154218962-a197022b5858?auto=format&fit=crop&w=1200&q=80',
            270, 0, 1, NULL,
            '065a37e1d8da71f5b6839c5c485612fbda0b8e915d90b6c75884e672595cc619', NULL);
END

-- Tin 23: Bán Đất nền ven biển Ngũ Hành Sơn gần bã (Sale - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Bán Đất nền ven biển Ngũ Hành Sơn gần bãi tắm Mỹ Khê xây khách sạn')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Bán Đất nền ven biển Ngũ Hành Sơn gần bãi tắm Mỹ Khê xây khách sạn',
            N'Lô đất vuông vắn tuyệt đẹp cách bãi biển Mỹ Khê chỉ 200m. Mặt tiền 9m sâu 20m, đường nhựa 11.5m vỉa hè rộng. Phù hợp xây dựng toà nhà căn hộ dịch vụ hoặc khách sạn mini phục vụ khách du lịch quốc tế.',
            6900000000, 180, 0, 0,
            N'Đường Võ Nguyên Giáp, Phường Mỹ An', N'Đà Nẵng', N'Ngũ Hành Sơn', N'Đông Bắc',
            'Sale', 'Approved', @Owner10Id,
            DATEADD(HOUR, -69, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1500382017468-9049fed747ef?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1500534623283-312aade485b7?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1513836279014-a89f7a76ae86?auto=format&fit=crop&w=1200&q=80',
            320, 0, 1, NULL,
            '180fb1ef6b7b157bde71fbaa664b782920b7e68e6c47e4cba0b2fc50e1ec4bf1', NULL);
END

-- Tin 24: Cho thuê Căn hộ cao cấp Azura Sông Hàn 2 (Rent - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Cho thuê Căn hộ cao cấp Azura Sông Hàn 2PN đầy đủ tiện nghi view Cầu Thuận Phước')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Cho thuê Căn hộ cao cấp Azura Sông Hàn 2PN đầy đủ tiện nghi view Cầu Thuận Phước',
            N'Căn hộ 2 phòng ngủ toà Azura ngay bờ đông sông Hàn. Cửa kính cong panorama đón trọn gió biển và ánh sáng tự nhiên. Tiện ích hồ bơi lớn, phòng gym cao cấp, liền kề trung tâm thương mại Vincom Plaza Đà Nẵng.',
            16000000, 80, 2, 2,
            N'Số 339 Trần Hưng Đạo, Phường An Hải Bắc', N'Đà Nẵng', N'Sơn Trà', N'Tây Bắc',
            'Rent', 'Approved', @AgentId,
            DATEADD(HOUR, -72, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1522708323590-d24dbb6b0267?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1502005229762-ae1b46000e0b?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1493809842364-78817add7ffb?auto=format&fit=crop&w=1200&q=80',
            155, 0, 1, NULL,
            '33d0836e7a46834460a4b0fb9445c0e8ff2a7350068b3576e130357f62cd2eed', NULL);
END

-- Tin 25: Bán Nhà liền kề Vinhomes Marina Cầu Rào  (Sale - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Bán Nhà liền kề Vinhomes Marina Cầu Rào 2 phong cách Địa Trung Hải')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Bán Nhà liền kề Vinhomes Marina Cầu Rào 2 phong cách Địa Trung Hải',
            N'Bán nhà liền kề hoàn thiện ngoài KĐT Vinhomes Marina Cầu Rào 2 Hải Phòng. Diện tích 105m2 xây 4 tầng thô, thiết kế mái vòm phong cách Hy Lạp rực rỡ. Tiện ích hồ điều hoà 7.2ha, bến du thuyền cao cấp.',
            9600000000, 105, 4, 4,
            N'KĐT Vinhomes Marina, Phường Vĩnh Niệm', N'Hải Phòng', N'Lê Chân', N'Đông Nam',
            'Sale', 'Approved', @SellerId,
            DATEADD(HOUR, -75, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1570129477492-45c003edd2be?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1568605117036-5fe5e7bab0b7?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1580587771525-78b9dba3b914?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600566753190-17f0baa2a6c3?auto=format&fit=crop&w=1200&q=80',
            210, 0, 1, NULL,
            'd039925de247c33907a56d7fccb41cf1d4f61f650fca1323d948d82ccc447caa', NULL);
END

-- Tin 26: Bán Căn hộ 2PN Hoàng Huy Grand Tower Hồn (Sale - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Bán Căn hộ 2PN Hoàng Huy Grand Tower Hồng Bàng nhà mới nhận bàn giao')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Bán Căn hộ 2PN Hoàng Huy Grand Tower Hồng Bàng nhà mới nhận bàn giao',
            N'Cần bán căn hộ 2 phòng ngủ 2 vệ sinh toà tháp 37 tầng Hoàng Huy Grand Tower. Vị trí cửa ngõ thành phố Hải Phòng, gần nút giao thông Nam Cầu Bính. Nhà mới bàn giao chưa ở, đã có sàn gỗ trần thạch cao.',
            2300000000, 68, 2, 2,
            N'Số 2A Sở Dầu, Phường Sở Dầu', N'Hải Phòng', N'Hồng Bàng', N'Tây',
            'Sale', 'Approved', @AgentId,
            DATEADD(HOUR, -78, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1545324418-cc1a3fa10c00?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1560448204-e02f11c3d0e2?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1484154218962-a197022b5858?auto=format&fit=crop&w=1200&q=80',
            165, 0, 1, NULL,
            '6b38491737e321219673051d7f7e57b17c926f1d65780d9c12006ef0677e9039', NULL);
END

-- Tin 27: Cho thuê Căn hộ Minato Residence Lê Chân (Rent - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Cho thuê Căn hộ Minato Residence Lê Chân 2PN tiêu chuẩn Nhật Bản')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Cho thuê Căn hộ Minato Residence Lê Chân 2PN tiêu chuẩn Nhật Bản',
            N'Cho thuê căn hộ 2 phòng ngủ chung cư cao cấp The Minato Residence. Dự án do chủ đầu tư Nhật Bản phát triển với chất lượng xây dựng vượt trội. Nội thất sang trọng tối giản, khu vực tập trung nhiều chuyên gia nước ngoài.',
            14000000, 75, 2, 2,
            N'Khu đô thị Ven Sông Lạch Tray, Vĩnh Niệm', N'Hải Phòng', N'Lê Chân', N'Đông Bắc',
            'Rent', 'Approved', @LandlordId,
            DATEADD(HOUR, -81, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1522708323590-d24dbb6b0267?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1502005229762-ae1b46000e0b?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1493809842364-78817add7ffb?auto=format&fit=crop&w=1200&q=80',
            185, 0, 1, NULL,
            '4ae0d169d3e6d18a2a8dd7db825d8c5a9955f2db8f0967dcabb2d9112699291a', NULL);
END

-- Tin 28: Bán Căn hộ 2PN Bcons City Dĩ An liền kề  (Sale - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Bán Căn hộ 2PN Bcons City Dĩ An liền kề Làng Đại Học giá tốt')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Bán Căn hộ 2PN Bcons City Dĩ An liền kề Làng Đại Học giá tốt',
            N'Bán căn hộ 2 phòng ngủ 2 phòng tắm dự án Bcons City mặt tiền đường Thống Nhất rộng 32m. Vị trí đắc địa đối diện KTX Đại học Quốc gia TP.HCM, kết nối bến xe Miền Đông mới trong 5 phút. Phù hợp an cư hoặc cho thuê sinh lời.',
            1850000000, 53, 2, 2,
            N'Đường Thống Nhất, Phường Đông Hòa', N'Bình Dương', N'Dĩ An', N'Đông Nam',
            'Sale', 'Approved', @SellerId,
            DATEADD(HOUR, -84, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1545324418-cc1a3fa10c00?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1560448204-e02f11c3d0e2?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1484154218962-a197022b5858?auto=format&fit=crop&w=1200&q=80',
            230, 0, 1, NULL,
            'c1a17aaee4c431dfe809c28a34485e9901c6e7cb05a79bc09e95e18e09baedbb', NULL);
END

-- Tin 29: Bán Kho xưởng 1200m2 KCN VSIP 1 Thuận An (Sale - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Bán Kho xưởng 1200m2 KCN VSIP 1 Thuận An đường xe cont 40 feet')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Bán Kho xưởng 1200m2 KCN VSIP 1 Thuận An đường xe cont 40 feet',
            N'Bán nhà xưởng công nghiệp quy mô 1200m2 tại KCN VSIP 1 Thuận An Bình Dương. Nhà xưởng cao thoáng 8.5m, có văn phòng điều hành 2 tầng, hệ thống chiếu sáng công nghiệp và PCCC đầy đủ. Đường nội bộ rộng 16m xe tải nặng ra vào.',
            16500000000, 1200, 0, 2,
            N'Đường Đại Độc Lập, KCN VSIP 1', N'Bình Dương', N'Thuận An', N'Nam',
            'Sale', 'Approved', @Owner10Id,
            DATEADD(HOUR, -87, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1586528116311-ad8dd3c8310d?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1587293852726-70cdb56c2866?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1581092160607-ee22621dd758?auto=format&fit=crop&w=1200&q=80',
            140, 0, 1, NULL,
            '5ab0a789325eaa84d6e595da76292f2041c763a7b4cc594121a8760e71a681cd', NULL);
END

-- Tin 30: Cho thuê Nhà xưởng sản xuất KCN Mỹ Phước (Rent - Approved)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Cho thuê Nhà xưởng sản xuất KCN Mỹ Phước 3 Bến Cát trạm điện riêng')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Cho thuê Nhà xưởng sản xuất KCN Mỹ Phước 3 Bến Cát trạm điện riêng',
            N'Cho thuê xưởng diện tích 1000m2 tại KCN Mỹ Phước 3 Bến Cát. Trang bị sẵn trạm biến áp 400kVA, văn phòng làm việc máy lạnh đầy đủ. Giấy tờ pháp lý hoàn công đầy đủ, hỗ trợ cấp phép đầu tư FDI nhanh chóng.',
            48000000, 1000, 0, 2,
            N'Khu Công Nghiệp Mỹ Phước 3, Phường Thới Hòa', N'Bình Dương', N'Bến Cát', N'Tây Nam',
            'Rent', 'Approved', @LandlordId,
            DATEADD(HOUR, -90, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1586528116311-ad8dd3c8310d?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1587293852726-70cdb56c2866?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1581092160607-ee22621dd758?auto=format&fit=crop&w=1200&q=80',
            195, 0, 1, NULL,
            '441e9ff86eb82c263a78ccab3b9d5759808b712974043195068d2e127968bd78', NULL);
END

-- Tin 31: Bán Căn hộ 3PN Sunshine City Ciputra Bắc (Sale - Pending)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Bán Căn hộ 3PN Sunshine City Ciputra Bắc Từ Liêm view sông Hồng')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Bán Căn hộ 3PN Sunshine City Ciputra Bắc Từ Liêm view sông Hồng',
            N'Căn hộ 3 phòng ngủ toà S3 Sunshine City Ciputra. Căn góc view panorama sông Hồng và cầu Thăng Long tuyệt đẹp. Nội thất dát vàng sang trọng, hệ sinh thái Smart Home điều khiển bằng điện thoại.',
            6200000000, 98, 3, 2,
            N'Khu đô thị Nam Thăng Long, Phường Đông Ngạc', N'Hà Nội', N'Bắc Từ Liêm', N'Bắc',
            'Sale', 'Pending', @SellerId,
            DATEADD(HOUR, -93, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1545324418-cc1a3fa10c00?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1560448204-e02f11c3d0e2?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1484154218962-a197022b5858?auto=format&fit=crop&w=1200&q=80',
            15, 0, 1, NULL,
            'bfdc25f317497a77e2176822826cb8f3bdb80bcddf34cd089ed60b0146179973', NULL);
END

-- Tin 32: Cho thuê Căn hộ The Sun Avenue Mai Chí T (Rent - Pending)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Cho thuê Căn hộ The Sun Avenue Mai Chí Thọ Q2 2PN full nội thất')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Cho thuê Căn hộ The Sun Avenue Mai Chí Thọ Q2 2PN full nội thất',
            N'Cho thuê căn 2 phòng ngủ 2WC tháp 4 The Sun Avenue. Nội thất hiện đại trang bị đầy đủ máy giặt, lò vi sóng, sofa nỉ. Vị trí giao thông thuận tiện qua hầm Thủ Thiêm sang Quận 1 chỉ 10 phút.',
            15000000, 76, 2, 2,
            N'Số 28 Mai Chí Thọ, Phường An Phú', N'Hồ Chí Minh', N'Thành phố Thủ Đức', N'Đông',
            'Rent', 'Pending', @LandlordId,
            DATEADD(HOUR, -96, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1522708323590-d24dbb6b0267?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1502005229762-ae1b46000e0b?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1493809842364-78817add7ffb?auto=format&fit=crop&w=1200&q=80',
            22, 0, 1, NULL,
            '2e95bbe5d211165ae7b40b3d46cdb174723e97e76ab7305b37682dbd9e13cac2', NULL);
END

-- Tin 33: Bán Nhà phố shophouse Verosa Park Khang  (Sale - Pending)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Bán Nhà phố shophouse Verosa Park Khang Điền TP Thủ Đức tiện kinh doanh')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Bán Nhà phố shophouse Verosa Park Khang Điền TP Thủ Đức tiện kinh doanh',
            N'Nhà phố liền kề thương mại Verosa Park Khang Điền. Diện tích 5x24m xây 1 trệt 2 lầu mái ngói cổ điển. Khu compound biệt lập cao cấp với 2 công viên cảnh quan và hồ nước trong lành.',
            13500000000, 120, 4, 4,
            N'Đường Liên Phường, Phường Phú Hữu', N'Hồ Chí Minh', N'Thành phố Thủ Đức', N'Đông Nam',
            'Sale', 'Pending', @AgentId,
            DATEADD(HOUR, -99, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1600607687939-ce8a6c25118c?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600566753376-12c8ab7fb75b?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600585154526-990dced4db0d?auto=format&fit=crop&w=1200&q=80',
            18, 0, 1, NULL,
            'b418dd591d1da1df86d1b9af20b1780355ab999d8b713159112d3dd26a037be8', NULL);
END

-- Tin 34: Cho thuê Nhà phố 4 tầng đường 2/9 Hải Ch (Rent - Pending)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Cho thuê Nhà phố 4 tầng đường 2/9 Hải Châu Đà Nẵng mở showroom văn phòng')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Cho thuê Nhà phố 4 tầng đường 2/9 Hải Châu Đà Nẵng mở showroom văn phòng',
            N'Nhà phố 4 tầng mặt tiền đường 2 Tháng 9, Hải Châu Đà Nẵng. Diện tích sàn 110m2/tầng, thang máy hiện đại, mặt kính cường lực sang trọng. Đoạn đường kinh doanh nhà hàng, showroom, văn phòng sầm uất.',
            35000000, 110, 4, 4,
            N'Số 215 Đường 2 Tháng 9, Phường Hòa Cường Bắc', N'Đà Nẵng', N'Hải Châu', N'Đông',
            'Rent', 'Pending', @LandlordId,
            DATEADD(HOUR, -102, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1570129477492-45c003edd2be?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1568605117036-5fe5e7bab0b7?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1580587771525-78b9dba3b914?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600566753190-17f0baa2a6c3?auto=format&fit=crop&w=1200&q=80',
            10, 0, 1, NULL,
            '6a41651bb398fec4443ff0e0c2edbf814835b641cedc81499b47d798c2333eb2', NULL);
END

-- Tin 35: Bán Căn hộ Diamond Crown Hải Phòng view  (Sale - Pending)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Bán Căn hộ Diamond Crown Hải Phòng view ngã tư Lê Hồng Phong')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Bán Căn hộ Diamond Crown Hải Phòng view ngã tư Lê Hồng Phong',
            N'Căn hộ cao cấp toà tháp đôi kim cương Diamond Crown Hải Phòng. Thiết kế kết cấu Diagrid độc đáo biểu tượng của thành phố Cảng. Bàn giao thiết bị thông minh chuẩn 5 sao quốc tế.',
            4100000000, 82, 2, 2,
            N'Ngã tư Lê Hồng Phong và Nguyễn Bỉnh Khiêm', N'Hải Phòng', N'Ngô Quyền', N'Đông Nam',
            'Sale', 'Pending', @Owner10Id,
            DATEADD(HOUR, -105, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1545324418-cc1a3fa10c00?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1560448204-e02f11c3d0e2?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1484154218962-a197022b5858?auto=format&fit=crop&w=1200&q=80',
            12, 0, 1, NULL,
            'f505563e0b5eafd5a9d8a8259a95d8f3d77f16f11d3edfde34d2cb655f53c2da', NULL);
END

-- Tin 36: Bán Đất thổ cư 150m2 Mặt tiền Quốc lộ 13 (Sale - Pending)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Bán Đất thổ cư 150m2 Mặt tiền Quốc lộ 13 Bến Cát sổ hồng riêng')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Bán Đất thổ cư 150m2 Mặt tiền Quốc lộ 13 Bến Cát sổ hồng riêng',
            N'Lô đất thổ cư 100% mặt tiền Quốc lộ 13 thị xã Bến Cát Bình Dương. Diện tích 6x25m vuông vức, khu dân cư đông đúc cạnh trường Đại học Việt Đức. Thuận tiện xây dựng nhà ở kết hợp kinh doanh buôn bán.',
            3200000000, 150, 0, 0,
            N'Quốc lộ 13, Phường Mỹ Phước', N'Bình Dương', N'Bến Cát', N'Tây',
            'Sale', 'Pending', @SellerId,
            DATEADD(HOUR, -108, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1500382017468-9049fed747ef?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1500534623283-312aade485b7?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1513836279014-a89f7a76ae86?auto=format&fit=crop&w=1200&q=80',
            14, 0, 1, NULL,
            'd17c5a432ac7731629e952c9bcfb95b9beef2386a2924b1418414d3c1ce7717e', NULL);
END

-- Tin 37: Bán Căn hộ chung cư giá rẻ Cầu Giấy cắt  (Sale - Rejected)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Bán Căn hộ chung cư giá rẻ Cầu Giấy cắt lỗ sâu')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Bán Căn hộ chung cư giá rẻ Cầu Giấy cắt lỗ sâu',
            N'Cần bán gấp căn hộ chung cư mini ngõ Trần Duy Hưng Cầu Giấy. Diện tích 55m2 có 2 phòng ngủ. Giá rẻ bất ngờ hỗ trợ vay vốn ngân hàng tối đa.',
            950000000, 55, 2, 1,
            N'Ngõ 110 Trần Duy Hưng, Trung Hòa', N'Hà Nội', N'Cầu Giấy', N'Tây Nam',
            'Sale', 'Rejected', @AgentId,
            DATEADD(HOUR, -111, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1545324418-cc1a3fa10c00?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1560448204-e02f11c3d0e2?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1484154218962-a197022b5858?auto=format&fit=crop&w=1200&q=80',
            45, 0, 1, NULL,
            'a6feba69989581eee0f9f2f605ae3fc3e8c15effff5a323be67c2fe9f33eb06f', N'Hình ảnh mờ, dính watermark trang web khác, vi phạm quy chuẩn ảnh thực tế của sàn.');
END

-- Tin 38: Bán Biệt thự Thảo Điền Quận 2 ven sông g (Sale - Rejected)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Bán Biệt thự Thảo Điền Quận 2 ven sông giá rẻ bất ngờ')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Bán Biệt thự Thảo Điền Quận 2 ven sông giá rẻ bất ngờ',
            N'Bán căn biệt thự ven sông Thảo Điền Quận 2 diện tích 250m2 giá chỉ 15 tỷ. Nhà đẹp long lanh, vị trí siêu vip, liên hệ ngay để chốt cọc trong ngày.',
            15000000000, 250, 4, 4,
            N'Đường Nguyễn Văn Hưởng, Phường Thảo Điền', N'Hồ Chí Minh', N'Thành phố Thủ Đức', N'Đông Nam',
            'Sale', 'Rejected', @Owner10Id,
            DATEADD(HOUR, -114, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1613490493576-7fde63acd811?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1512917774080-9991f1c4c750?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600596542815-ffad4c1539a9?auto=format&fit=crop&w=1200&q=80',
            68, 0, 1, NULL,
            '1bd10885b17ba81b484ea9679719c5930f3621746f8217314233892a0cc77d0e', N'Tin bị gỡ do nhiều người dùng báo cáo sai lệch mức giá thực tế và chủ nhà đã xác nhận đã giao dịch xong.');
END

-- Tin 39: Cho thuê Căn hộ view biển Sơn Trà giá cự (Rent - Rejected)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Cho thuê Căn hộ view biển Sơn Trà giá cực mềm')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Cho thuê Căn hộ view biển Sơn Trà giá cực mềm',
            N'Cho thuê căn hộ 1 phòng ngủ đường Hoàng Sa Sơn Trà Đà Nẵng. View biển thoáng đãng, giá chỉ 4 triệu/tháng bao điện nước, cọc trước 3 tháng.',
            4000000, 40, 1, 1,
            N'Đường Hoàng Sa, Phường Thọ Quang', N'Đà Nẵng', N'Sơn Trà', N'Đông',
            'Rent', 'Rejected', @LandlordId,
            DATEADD(HOUR, -117, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1536376072261-38c75010e6c9?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1505691938895-1758d7feb511?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1512915922686-57c11dde9b6b?auto=format&fit=crop&w=1200&q=80',
            33, 0, 1, NULL,
            'eba3a0ab775c57588b1c2e66865eaadad197b5b989493f77bffa4996ca5ace5d', N'Thông tin địa chỉ không có thực, số điện thoại liên hệ không đúng chính chủ.');
END

-- Tin 40: Bán Đất dự án phân lô Dĩ An cam kết lợi  (Sale - Rejected)
IF NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Bán Đất dự án phân lô Dĩ An cam kết lợi nhuận 50%')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint, RejectReason)
    VALUES (N'Bán Đất dự án phân lô Dĩ An cam kết lợi nhuận 50%',
            N'Cơ hội đầu tư vàng đất nền Dĩ An Bình Dương. Cam kết lợi nhuận tối thiểu 50%/năm, hỗ trợ mua lại nếu không tăng giá, tặng ngay 5 chỉ vàng SJC khi đặt cọc.',
            1100000000, 80, 0, 0,
            N'Đường ĐT743A, Phường Bình An', N'Bình Dương', N'Dĩ An', N'Nam',
            'Sale', 'Rejected', @SellerId,
            DATEADD(HOUR, -120, GETDATE()), GETDATE(),
            N'https://images.unsplash.com/photo-1500382017468-9049fed747ef?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1500534623283-312aade485b7?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1513836279014-a89f7a76ae86?auto=format&fit=crop&w=1200&q=80',
            52, 0, 1, NULL,
            'f9729d1053872a05e7abb05a689f7866e2ee645556c8f5b0c982c7fef1f9acef', N'Nội dung mô tả chứa từ khóa spam quảng cáo và liên kết ngoài không được phép, không đúng quy định sàn.');
END

-- ====================================================================
-- BẢNG LEADS: THÊM 12 LỊCH HẸN / YÊU CẦU TƯ VẤN THỰC TẾ
-- ====================================================================
DECLARE @TargetListingId INT, @TargetOwnerId INT;

IF NOT EXISTS (SELECT 1 FROM Leads WHERE CustomerPhone = '0912345678' AND Notes = N'Tôi muốn hẹn xem nhà vào 9h sáng thứ 7 tuần này.')
BEGIN
    SET @TargetListingId = (SELECT TOP 1 Id FROM Listings WHERE Title = N'Bán Nhà phố Mặt tiền Phố Huế Hoàn Kiếm vị trí kim cương kinh doanh đỉnh');
    SET @TargetOwnerId = (SELECT TOP 1 OwnerId FROM Listings WHERE Id = @TargetListingId);
    IF @TargetListingId IS NOT NULL
    BEGIN
        INSERT INTO Leads (ListingId, OwnerId, CustomerName, CustomerPhone, CustomerEmail, Notes, Status, ResponseMessage, RespondedAt, CreatedAt)
        VALUES (@TargetListingId, @TargetOwnerId, N'Trần Quốc Tuấn', '0912345678', 'tuan.tq@gmail.com', N'Tôi muốn hẹn xem nhà vào 9h sáng thứ 7 tuần này.', 'VIEWING', N'Đã liên hệ xác nhận lịch xem nhà với khách lúc 9h sáng thứ 7', DATEADD(HOUR, -4, GETDATE()), DATEADD(HOUR, -8, GETDATE()));
    END
END

IF NOT EXISTS (SELECT 1 FROM Leads WHERE CustomerPhone = '0987654321' AND Notes = N'Nhà có sổ đỏ sẵn sàng công chứng luôn không bạn?')
BEGIN
    SET @TargetListingId = (SELECT TOP 1 Id FROM Listings WHERE Title = N'Bán Nhà phố Mặt tiền Phố Huế Hoàn Kiếm vị trí kim cương kinh doanh đỉnh');
    SET @TargetOwnerId = (SELECT TOP 1 OwnerId FROM Listings WHERE Id = @TargetListingId);
    IF @TargetListingId IS NOT NULL
    BEGIN
        INSERT INTO Leads (ListingId, OwnerId, CustomerName, CustomerPhone, CustomerEmail, Notes, Status, ResponseMessage, RespondedAt, CreatedAt)
        VALUES (@TargetListingId, @TargetOwnerId, N'Nguyễn Thu Hà', '0987654321', 'ha.nt@yahoo.com', N'Nhà có sổ đỏ sẵn sàng công chứng luôn không bạn?', 'CONSULTING', N'Đã gọi điện tư vấn và gửi bản sao sổ đỏ qua Zalo cho khách', DATEADD(HOUR, -8, GETDATE()), DATEADD(HOUR, -16, GETDATE()));
    END
END

IF NOT EXISTS (SELECT 1 FROM Leads WHERE CustomerPhone = '0909123456' AND Notes = N'I would like to rent this apartment for 1 year starting next month.')
BEGIN
    SET @TargetListingId = (SELECT TOP 1 Id FROM Listings WHERE Title = N'Cho thuê Căn hộ 2PN Landmark 4 Vinhomes Central Park view sông cực đẹp');
    SET @TargetOwnerId = (SELECT TOP 1 OwnerId FROM Listings WHERE Id = @TargetListingId);
    IF @TargetListingId IS NOT NULL
    BEGIN
        INSERT INTO Leads (ListingId, OwnerId, CustomerName, CustomerPhone, CustomerEmail, Notes, Status, ResponseMessage, RespondedAt, CreatedAt)
        VALUES (@TargetListingId, @TargetOwnerId, N'David Miller', '0909123456', 'david.miller@expats.com', N'I would like to rent this apartment for 1 year starting next month.', 'CONSULTING', N'Đã thương lượng hợp đồng thuê 1 năm, đang soạn thảo hợp đồng song ngữ', DATEADD(HOUR, -6, GETDATE()), DATEADD(HOUR, -12, GETDATE()));
    END
END

IF NOT EXISTS (SELECT 1 FROM Leads WHERE CustomerPhone = '0934567890' AND Notes = N'Có thương lượng bớt phí quản lý được không chủ nhà?')
BEGIN
    SET @TargetListingId = (SELECT TOP 1 Id FROM Listings WHERE Title = N'Cho thuê Căn hộ 2PN Landmark 4 Vinhomes Central Park view sông cực đẹp');
    SET @TargetOwnerId = (SELECT TOP 1 OwnerId FROM Listings WHERE Id = @TargetListingId);
    IF @TargetListingId IS NOT NULL
    BEGIN
        INSERT INTO Leads (ListingId, OwnerId, CustomerName, CustomerPhone, CustomerEmail, Notes, Status, ResponseMessage, RespondedAt, CreatedAt)
        VALUES (@TargetListingId, @TargetOwnerId, N'Lê Phương Mai', '0934567890', 'phuongmai.le@gmail.com', N'Có thương lượng bớt phí quản lý được không chủ nhà?', 'NEW', NULL, NULL, DATEADD(HOUR, -0, GETDATE()));
    END
END

IF NOT EXISTS (SELECT 1 FROM Leads WHERE CustomerPhone = '0977889900' AND Notes = N'Tôi muốn đặt cọc giữ chỗ căn này.')
BEGIN
    SET @TargetListingId = (SELECT TOP 1 Id FROM Listings WHERE Title = N'Bán Căn hộ The Filmore Da Nang 2PN view trực diện Cầu Rồng sông Hàn');
    SET @TargetOwnerId = (SELECT TOP 1 OwnerId FROM Listings WHERE Id = @TargetListingId);
    IF @TargetListingId IS NOT NULL
    BEGIN
        INSERT INTO Leads (ListingId, OwnerId, CustomerName, CustomerPhone, CustomerEmail, Notes, Status, ResponseMessage, RespondedAt, CreatedAt)
        VALUES (@TargetListingId, @TargetOwnerId, N'Hoàng Anh Dũng', '0977889900', 'dunghoang@vietinbank.vn', N'Tôi muốn đặt cọc giữ chỗ căn này.', 'DEALT', N'Khách đã đặt cọc thành công 200 triệu tại văn phòng công chứng', DATEADD(HOUR, -2, GETDATE()), DATEADD(HOUR, -4, GETDATE()));
    END
END

IF NOT EXISTS (SELECT 1 FROM Leads WHERE CustomerPhone = '0966554433' AND Notes = N'Tôi cần thuê gấp trong tuần này để kịp chuyển công tác.')
BEGIN
    SET @TargetListingId = (SELECT TOP 1 Id FROM Listings WHERE Title = N'Cho thuê Căn hộ The Filmore Da Nang 2PN full nội thất cao cấp view sông Hàn');
    SET @TargetOwnerId = (SELECT TOP 1 OwnerId FROM Listings WHERE Id = @TargetListingId);
    IF @TargetListingId IS NOT NULL
    BEGIN
        INSERT INTO Leads (ListingId, OwnerId, CustomerName, CustomerPhone, CustomerEmail, Notes, Status, ResponseMessage, RespondedAt, CreatedAt)
        VALUES (@TargetListingId, @TargetOwnerId, N'Phạm Quỳnh Chi', '0966554433', 'quynhchi.danang@gmail.com', N'Tôi cần thuê gấp trong tuần này để kịp chuyển công tác.', 'CONSULTING', N'Đã liên hệ hướng dẫn khách chuyển cọc giữ phòng và hẹn nhận nhà ngày 25', DATEADD(HOUR, -6, GETDATE()), DATEADD(HOUR, -12, GETDATE()));
    END
END

IF NOT EXISTS (SELECT 1 FROM Leads WHERE CustomerPhone = '0915678901' AND Notes = N'Căn này có vay được ngân hàng Techcombank gói 70% không?')
BEGIN
    SET @TargetListingId = (SELECT TOP 1 Id FROM Listings WHERE Title = N'Bán Căn hộ 3PN góc toà S1 Vinhomes Smart City Tây Mỗ ban công Đông Nam');
    SET @TargetOwnerId = (SELECT TOP 1 OwnerId FROM Listings WHERE Id = @TargetListingId);
    IF @TargetListingId IS NOT NULL
    BEGIN
        INSERT INTO Leads (ListingId, OwnerId, CustomerName, CustomerPhone, CustomerEmail, Notes, Status, ResponseMessage, RespondedAt, CreatedAt)
        VALUES (@TargetListingId, @TargetOwnerId, N'Vũ Mạnh Hùng', '0915678901', 'hungmanh.vu@gmail.com', N'Căn này có vay được ngân hàng Techcombank gói 70% không?', 'CONSULTING', N'Đã kết nối với chuyên viên tín dụng Techcombank tư vấn gói lãi suất 0% 18 tháng', DATEADD(HOUR, -10, GETDATE()), DATEADD(HOUR, -20, GETDATE()));
    END
END

IF NOT EXISTS (SELECT 1 FROM Leads WHERE CustomerPhone = '0989012345' AND Notes = N'Đường trước đất ô tô 7 chỗ có vào được tận nơi không?')
BEGIN
    SET @TargetListingId = (SELECT TOP 1 Id FROM Listings WHERE Title = N'Bán Đất nền phân lô KĐT Nam An Khánh Hoài Đức sổ đỏ trao tay');
    SET @TargetOwnerId = (SELECT TOP 1 OwnerId FROM Listings WHERE Id = @TargetListingId);
    IF @TargetListingId IS NOT NULL
    BEGIN
        INSERT INTO Leads (ListingId, OwnerId, CustomerName, CustomerPhone, CustomerEmail, Notes, Status, ResponseMessage, RespondedAt, CreatedAt)
        VALUES (@TargetListingId, @TargetOwnerId, N'Đặng Thị Thảo', '0989012345', 'thaodang@fpt.com.vn', N'Đường trước đất ô tô 7 chỗ có vào được tận nơi không?', 'VIEWING', N'Đã dẫn khách đi thực địa xem vị trí lô đất, khách ưng ý vị trí', DATEADD(HOUR, -12, GETDATE()), DATEADD(HOUR, -24, GETDATE()));
    END
END

IF NOT EXISTS (SELECT 1 FROM Leads WHERE CustomerPhone = '0903456789' AND Notes = N'Cần thuê mặt bằng mở chuỗi cafe trà sữa cao cấp.')
BEGIN
    SET @TargetListingId = (SELECT TOP 1 Id FROM Listings WHERE Title = N'Cho thuê Shophouse chân đế Times City Park Hill Minh Khai kinh doanh sầm uất');
    SET @TargetOwnerId = (SELECT TOP 1 OwnerId FROM Listings WHERE Id = @TargetListingId);
    IF @TargetListingId IS NOT NULL
    BEGIN
        INSERT INTO Leads (ListingId, OwnerId, CustomerName, CustomerPhone, CustomerEmail, Notes, Status, ResponseMessage, RespondedAt, CreatedAt)
        VALUES (@TargetListingId, @TargetOwnerId, N'Công ty TNHH F&B Sài Gòn', '0903456789', 'contact@fb-saigon.vn', N'Cần thuê mặt bằng mở chuỗi cafe trà sữa cao cấp.', 'NEW', NULL, NULL, DATEADD(HOUR, -0, GETDATE()));
    END
END

IF NOT EXISTS (SELECT 1 FROM Leads WHERE CustomerPhone = '0923456789' AND Notes = N'Căn hộ còn thương lượng không bạn ơi?')
BEGIN
    SET @TargetListingId = (SELECT TOP 1 Id FROM Listings WHERE Title = N'Bán Căn hộ 2PN Masteri Thảo Điền tháp T3 view xa lộ Hà Nội thoáng đãng');
    SET @TargetOwnerId = (SELECT TOP 1 OwnerId FROM Listings WHERE Id = @TargetListingId);
    IF @TargetListingId IS NOT NULL
    BEGIN
        INSERT INTO Leads (ListingId, OwnerId, CustomerName, CustomerPhone, CustomerEmail, Notes, Status, ResponseMessage, RespondedAt, CreatedAt)
        VALUES (@TargetListingId, @TargetOwnerId, N'Ngô Bảo Châu', '0923456789', 'chau.ngo@hcmut.edu.vn', N'Căn hộ còn thương lượng không bạn ơi?', 'CANCELED', N'Khách đã chọn mua căn khác cùng toà nhà do cần nhận nhà gấp', DATEADD(HOUR, -14, GETDATE()), DATEADD(HOUR, -28, GETDATE()));
    END
END

IF NOT EXISTS (SELECT 1 FROM Leads WHERE CustomerPhone = '0938112233' AND Notes = N'Xưởng có hệ thống chữa cháy sprinkler tự động không?')
BEGIN
    SET @TargetListingId = (SELECT TOP 1 Id FROM Listings WHERE Title = N'Cho thuê Kho xưởng 800m2 KCN Tân Bình tiêu chuẩn PCCC tự động đường cont');
    SET @TargetOwnerId = (SELECT TOP 1 OwnerId FROM Listings WHERE Id = @TargetListingId);
    IF @TargetListingId IS NOT NULL
    BEGIN
        INSERT INTO Leads (ListingId, OwnerId, CustomerName, CustomerPhone, CustomerEmail, Notes, Status, ResponseMessage, RespondedAt, CreatedAt)
        VALUES (@TargetListingId, @TargetOwnerId, N'Trần Đình Trọng', '0938112233', 'trong.logistics@gmail.com', N'Xưởng có hệ thống chữa cháy sprinkler tự động không?', 'CONSULTING', N'Đã gửi hồ sơ nghiệm thu PCCC qua email cho đại diện doanh nghiệp', DATEADD(HOUR, -8, GETDATE()), DATEADD(HOUR, -16, GETDATE()));
    END
END

IF NOT EXISTS (SELECT 1 FROM Leads WHERE CustomerPhone = '0908889999' AND Notes = N'Tôi muốn đặt lịch xem thực tế biệt thự cùng gia đình.')
BEGIN
    SET @TargetListingId = (SELECT TOP 1 Id FROM Listings WHERE Title = N'Bán Biệt thự Lâu đài Chateau Phú Mỹ Hưng Quận 7 view sông đẳng cấp thượng lưu');
    SET @TargetOwnerId = (SELECT TOP 1 OwnerId FROM Listings WHERE Id = @TargetListingId);
    IF @TargetListingId IS NOT NULL
    BEGIN
        INSERT INTO Leads (ListingId, OwnerId, CustomerName, CustomerPhone, CustomerEmail, Notes, Status, ResponseMessage, RespondedAt, CreatedAt)
        VALUES (@TargetListingId, @TargetOwnerId, N'Bà Nguyễn Thanh Vân', '0908889999', 'van.thanh@vinacapital.com', N'Tôi muốn đặt lịch xem thực tế biệt thự cùng gia đình.', 'VIEWING', N'Đã sắp xếp lịch tiếp đón khách VIP cùng gia đình vào chiều Chủ nhật', DATEADD(HOUR, -4, GETDATE()), DATEADD(HOUR, -8, GETDATE()));
    END
END

-- ====================================================================
-- BẢNG REPORTS: THÊM 8 BÁO CÁO VI PHẠM (ĐỦ CÁC TRƯỜNG HỢP TEST)
-- ====================================================================
DECLARE @RepListingId INT;

IF NOT EXISTS (SELECT 1 FROM Reports WHERE Details = N'Giá đăng trên web 15 tỷ nhưng liên hệ thì báo giá thật 38 tỷ, cố tình để giá thấp để kéo khách gọi.')
BEGIN
    SET @RepListingId = (SELECT TOP 1 Id FROM Listings WHERE Title = N'Bán Biệt thự Thảo Điền Quận 2 ven sông giá rẻ bất ngờ');
    IF @RepListingId IS NOT NULL
    BEGIN
        INSERT INTO Reports (ListingId, Reason, Details, ReporterName, ReporterPhone, Status, CreatedAt)
        VALUES (@RepListingId, N'Giá ảo câu khách', N'Giá đăng trên web 15 tỷ nhưng liên hệ thì báo giá thật 38 tỷ, cố tình để giá thấp để kéo khách gọi.', N'Lê Văn Hùng', '0912111222', 'Pending', DATEADD(HOUR, -3, GETDATE()));
    END
END

IF NOT EXISTS (SELECT 1 FROM Reports WHERE Details = N'Tôi đã đến tận nơi xem và hàng xóm bảo nhà đã bán cách đây 2 tháng, chủ mới đã ở.')
BEGIN
    SET @RepListingId = (SELECT TOP 1 Id FROM Listings WHERE Title = N'Bán Biệt thự Thảo Điền Quận 2 ven sông giá rẻ bất ngờ');
    IF @RepListingId IS NOT NULL
    BEGIN
        INSERT INTO Reports (ListingId, Reason, Details, ReporterName, ReporterPhone, Status, CreatedAt)
        VALUES (@RepListingId, N'Đã bán nhưng không gỡ tin', N'Tôi đã đến tận nơi xem và hàng xóm bảo nhà đã bán cách đây 2 tháng, chủ mới đã ở.', N'Trần Thị Mai', '0934333444', 'Pending', DATEADD(HOUR, -6, GETDATE()));
    END
END

IF NOT EXISTS (SELECT 1 FROM Reports WHERE Details = N'Toàn bộ hình ảnh là lấy từ dự án resort bên Thái Lan, không phải ảnh thực tế căn nhà.')
BEGIN
    SET @RepListingId = (SELECT TOP 1 Id FROM Listings WHERE Title = N'Bán Biệt thự Thảo Điền Quận 2 ven sông giá rẻ bất ngờ');
    IF @RepListingId IS NOT NULL
    BEGIN
        INSERT INTO Reports (ListingId, Reason, Details, ReporterName, ReporterPhone, Status, CreatedAt)
        VALUES (@RepListingId, N'Ảnh lấy trên mạng không đúng thực tế', N'Toàn bộ hình ảnh là lấy từ dự án resort bên Thái Lan, không phải ảnh thực tế căn nhà.', N'Nguyễn Đức Thắng', '0977555666', 'Pending', DATEADD(HOUR, -9, GETDATE()));
    END
END

IF NOT EXISTS (SELECT 1 FROM Reports WHERE Details = N'Địa chỉ ghi chung cư nhưng thực tế là nhà tập thể cũ nát xây cơi nới không an toàn.')
BEGIN
    SET @RepListingId = (SELECT TOP 1 Id FROM Listings WHERE Title = N'Bán Căn hộ chung cư giá rẻ Cầu Giấy cắt lỗ sâu');
    IF @RepListingId IS NOT NULL
    BEGIN
        INSERT INTO Reports (ListingId, Reason, Details, ReporterName, ReporterPhone, Status, CreatedAt)
        VALUES (@RepListingId, N'Tin đăng sai sự thật', N'Địa chỉ ghi chung cư nhưng thực tế là nhà tập thể cũ nát xây cơi nới không an toàn.', N'Phạm Hồng Quân', '0988777888', 'Resolved', DATEADD(HOUR, -15, GETDATE()));
    END
END

IF NOT EXISTS (SELECT 1 FROM Reports WHERE Details = N'Dự án ma chưa có quy hoạch 1/500 nhưng đã rao bán nhận tiền cọc khách hàng.')
BEGIN
    SET @RepListingId = (SELECT TOP 1 Id FROM Listings WHERE Title = N'Bán Đất dự án phân lô Dĩ An cam kết lợi nhuận 50%');
    IF @RepListingId IS NOT NULL
    BEGIN
        INSERT INTO Reports (ListingId, Reason, Details, ReporterName, ReporterPhone, Status, CreatedAt)
        VALUES (@RepListingId, N'Lừa đảo / Mạo danh chủ nhà', N'Dự án ma chưa có quy hoạch 1/500 nhưng đã rao bán nhận tiền cọc khách hàng.', N'Võ Văn Kiệt', '0909999000', 'Resolved', DATEADD(HOUR, -18, GETDATE()));
    END
END

IF NOT EXISTS (SELECT 1 FROM Reports WHERE Details = N'Nghi ngờ môi giới đăng trùng nhưng kiểm tra có hợp đồng ủy quyền phân phối hợp lệ.')
BEGIN
    SET @RepListingId = (SELECT TOP 1 Id FROM Listings WHERE Title = N'Bán Căn hộ 3PN góc toà S1 Vinhomes Smart City Tây Mỗ ban công Đông Nam');
    IF @RepListingId IS NOT NULL
    BEGIN
        INSERT INTO Reports (ListingId, Reason, Details, ReporterName, ReporterPhone, Status, CreatedAt)
        VALUES (@RepListingId, N'Trùng lặp tin đăng', N'Nghi ngờ môi giới đăng trùng nhưng kiểm tra có hợp đồng ủy quyền phân phối hợp lệ.', N'Hoàng Minh Tuấn', '0918222333', 'Dismissed', DATEADD(HOUR, -12, GETDATE()));
    END
END

IF NOT EXISTS (SELECT 1 FROM Reports WHERE Details = N'Gọi 5 cuộc vào các khung giờ khác nhau đều báo thuê bao không liên lạc được.')
BEGIN
    SET @RepListingId = (SELECT TOP 1 Id FROM Listings WHERE Title = N'Cho thuê Căn hộ view biển Sơn Trà giá cực mềm');
    IF @RepListingId IS NOT NULL
    BEGIN
        INSERT INTO Reports (ListingId, Reason, Details, ReporterName, ReporterPhone, Status, CreatedAt)
        VALUES (@RepListingId, N'Số điện thoại không liên lạc được', N'Gọi 5 cuộc vào các khung giờ khác nhau đều báo thuê bao không liên lạc được.', N'Bùi Thị Lan', '0944111333', 'Pending', DATEADD(HOUR, -6, GETDATE()));
    END
END

IF NOT EXISTS (SELECT 1 FROM Reports WHERE Details = N'Ghi diện tích 130m2 nhưng trong trích lục chỉ có 110m2 đất ở, còn lại là đất lưu không.')
BEGIN
    SET @RepListingId = (SELECT TOP 1 Id FROM Listings WHERE Title = N'Bán Đất nền phân lô KĐT Nam An Khánh Hoài Đức sổ đỏ trao tay');
    IF @RepListingId IS NOT NULL
    BEGIN
        INSERT INTO Reports (ListingId, Reason, Details, ReporterName, ReporterPhone, Status, CreatedAt)
        VALUES (@RepListingId, N'Sai lệch thông tin diện tích', N'Ghi diện tích 130m2 nhưng trong trích lục chỉ có 110m2 đất ở, còn lại là đất lưu không.', N'Đỗ Quang Vinh', '0966222444', 'Pending', DATEADD(HOUR, -9, GETDATE()));
    END
END



-- ====================================================================
-- BỔ SUNG TIN ĐÃ BÁN (SOLD), ĐÃ CHO THUÊ (RENTED) & MẪU KYC TỪ CHỐI
-- ====================================================================
DECLARE @SellerSoldId INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'seller@batdongsan.vn');
DECLARE @LandlordRentedId INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'landlord@batdongsan.vn');

-- 1. Mẫu tin Đã bán (Sold)
IF @SellerSoldId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Listings WHERE Status = 'Sold')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PropertyFingerprint)
    VALUES (N'[ĐÃ BÁN] Căn hộ 2PN Vinhomes West Point Đỗ Đức Dục full nội thất',
            N'Căn hộ 2 phòng ngủ tầng trung toà W2 Vinhomes West Point Nam Từ Liêm, đã giao dịch thành công qua sàn.',
            5400000000, 74, 2, 2, N'Đường Đỗ Đức Dục, Mễ Trì', N'Hà Nội', N'Nam Từ Liêm', N'Đông Nam',
            'Sale', 'Sold', @SellerSoldId, DATEADD(DAY, -10, GETDATE()), DATEADD(DAY, -1, GETDATE()),
            N'https://images.unsplash.com/photo-1545324418-cc1a3fa10c00?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?auto=format&fit=crop&w=1200&q=80',
            312, 0, 1, 'sold001fingerprint1234567890abcdef1234567890abcdef1234567890abcd');
END

-- 2. Mẫu tin Đã cho thuê (Rented)
IF @LandlordRentedId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Listings WHERE Status = 'Rented')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PropertyFingerprint)
    VALUES (N'[ĐÃ CHO THUÊ] Căn hộ 1PN Masteri An Phú Quận 2 view hồ bơi',
            N'Căn hộ 1 phòng ngủ đầy đủ nội thất cao cấp tại Masteri An Phú, đã ký hợp đồng cho thuê dài hạn.',
            14500000, 52, 1, 1, N'179 Xa Lộ Hà Nội, Thảo Điền', N'Hồ Chí Minh', N'Thành phố Thủ Đức', N'Đông',
            'Rent', 'Rented', @LandlordRentedId, DATEADD(DAY, -12, GETDATE()), DATEADD(DAY, -2, GETDATE()),
            N'https://images.unsplash.com/photo-1522708323590-d24dbb6b0267?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1560448204-e02f11c3d0e2?auto=format&fit=crop&w=1200&q=80',
            245, 0, 1, 'rented001fingerprint1234567890abcdef1234567890abcdef1234567890ab');
END

-- 3. Mẫu tài khoản & hồ sơ KYC Bị từ chối (Để kiểm tra giao diện Lý do từ chối & Nộp lại hồ sơ)
DECLARE @DefaultHash NVARCHAR(MAX) = '$2a$11$qNA0JOrSYqjFIXS/Z.kpjOSt./3QxrNL/BZHqEjK70cHOU/CDARY.';
IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'kyc_rejected@batdongsan.vn')
BEGIN
    INSERT INTO Users (Email, PasswordHash, FullName, Role, IsActive, CreatedAt, RemainingPushes, CurrentPackage, Phone, PhoneVerified, KycStatus, KycRejectReason)
    VALUES ('kyc_rejected@batdongsan.vn', @DefaultHash, N'Trần Văn Từ Chối KYC', 'Buyer', 1, DATEADD(DAY, -5, GETDATE()), 0, N'Thành viên thường', '0912345999', 1, 'Rejected', N'Ảnh chụp CCCD mặt trước bị mờ góc và lóa sáng, không đọc được số thẻ. Vui lòng chụp lại rõ nét cả 2 mặt và gửi lại hồ sơ.');
END

DECLARE @KycRejectedUser INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'kyc_rejected@batdongsan.vn');
IF @KycRejectedUser IS NOT NULL AND NOT EXISTS (SELECT 1 FROM KycRequests WHERE UserId = @KycRejectedUser)
BEGIN
    INSERT INTO KycRequests (UserId, FullName, Phone, IdCardNumber, IdCardFront, IdCardBack, TaxCode, TaxType, RequestedRole, Status, RejectReason, CreatedAt, ReviewedAt)
    VALUES
    (@KycRejectedUser, N'Trần Văn Từ Chối KYC', '0912345999', '038201009988',
     'https://images.unsplash.com/photo-1544717305-2782549b5136?auto=format&fit=crop&w=600&q=80',
     'https://images.unsplash.com/photo-1544717305-2782549b5136?auto=format&fit=crop&w=600&q=80',
     '0192837465', N'Cá nhân', 'Seller', 'REJECTED', 
     N'Ảnh chụp CCCD mặt trước bị mờ góc và lóa sáng, không đọc được số thẻ. Vui lòng chụp lại rõ nét cả 2 mặt và gửi lại hồ sơ.',
     DATEADD(DAY, -4, GETDATE()), DATEADD(DAY, -1, GETDATE()));
END
GO


-- ====================================================================
-- PHẦN BỔ SUNG AUDIT CHUYÊN SÂU: KYC APPROVED + TÀI KHOẢN HẾT LƯỢT + EXPIRED VIP + EDGE CASES
-- ====================================================================
DECLARE @DefaultHash NVARCHAR(MAX) = '$2a$11$qNA0JOrSYqjFIXS/Z.kpjOSt./3QxrNL/BZHqEjK70cHOU/CDARY.';
DECLARE @SellerUser INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'seller@batdongsan.vn');
DECLARE @LandlordUser INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'landlord@batdongsan.vn');
DECLARE @AgentUser INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'agent@batdongsan.vn');
DECLARE @AdminUser INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'admin@batdongsan.vn');

-- 1. Bổ sung hồ sơ KYC 'APPROVED' cho Seller, Landlord, Agent để Admin có đủ 3 Tab (Pending, Approved, Rejected)
IF @SellerUser IS NOT NULL AND NOT EXISTS (SELECT 1 FROM KycRequests WHERE UserId = @SellerUser AND Status = 'APPROVED')
BEGIN
    INSERT INTO KycRequests (UserId, FullName, Phone, IdCardNumber, IdCardFront, IdCardBack, TaxCode, TaxType, RequestedRole, BrokerLicenseNumber, BrokerLicenseImage, Status, CreatedAt, ReviewedAt, ReviewedBy)
    VALUES (@SellerUser, N'Nguyễn Văn Bán (Chính chủ)', '0987111222', '001200001122',
            'https://images.unsplash.com/photo-1544717305-2782549b5136?auto=format&fit=crop&w=600&q=80',
            'https://images.unsplash.com/photo-1544717305-2782549b5136?auto=format&fit=crop&w=600&q=80',
            '8123456789', N'Cá nhân', 'Seller', NULL, NULL, 'APPROVED', DATEADD(DAY, -20, GETDATE()), DATEADD(DAY, -19, GETDATE()), @AdminUser);
END

IF @LandlordUser IS NOT NULL AND NOT EXISTS (SELECT 1 FROM KycRequests WHERE UserId = @LandlordUser AND Status = 'APPROVED')
BEGIN
    INSERT INTO KycRequests (UserId, FullName, Phone, IdCardNumber, IdCardFront, IdCardBack, TaxCode, TaxType, RequestedRole, BrokerLicenseNumber, BrokerLicenseImage, Status, CreatedAt, ReviewedAt, ReviewedBy)
    VALUES (@LandlordUser, N'Lê Thị Cho Thuê Nhà', '0903333444', '079200003344',
            'https://images.unsplash.com/photo-1573496359142-b8d87734a5a2?auto=format&fit=crop&w=600&q=80',
            'https://images.unsplash.com/photo-1573496359142-b8d87734a5a2?auto=format&fit=crop&w=600&q=80',
            '8234567890', N'Cá nhân', 'Landlord', NULL, NULL, 'APPROVED', DATEADD(DAY, -18, GETDATE()), DATEADD(DAY, -17, GETDATE()), @AdminUser);
END

IF @AgentUser IS NOT NULL AND NOT EXISTS (SELECT 1 FROM KycRequests WHERE UserId = @AgentUser AND Status = 'APPROVED')
BEGIN
    INSERT INTO KycRequests (UserId, FullName, Phone, IdCardNumber, IdCardFront, IdCardBack, TaxCode, TaxType, RequestedRole, BrokerLicenseNumber, BrokerLicenseImage, Status, CreatedAt, ReviewedAt, ReviewedBy)
    VALUES (@AgentUser, N'Lê Hoàng Môi Giới BĐS', '0912555666', '038200005566',
            'https://images.unsplash.com/photo-1560250097-0b93528c311a?auto=format&fit=crop&w=600&q=80',
            'https://images.unsplash.com/photo-1560250097-0b93528c311a?auto=format&fit=crop&w=600&q=80',
            '0312555666', N'Doanh nghiệp / Hộ kinh doanh', 'Agent', N'BĐS-HN-2023-7788',
            'https://images.unsplash.com/photo-1450133064473-71024230f91b?auto=format&fit=crop&w=600&q=80',
            'APPROVED', DATEADD(DAY, -25, GETDATE()), DATEADD(DAY, -24, GETDATE()), @AdminUser);
END

-- 2. Tài khoản mẫu có RemainingPushes = 0 để test luồng chặn đẩy tin & gợi ý nạp gói
IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'nopush@batdongsan.vn')
BEGIN
    INSERT INTO Users (Email, PasswordHash, FullName, Role, IsActive, CreatedAt, RemainingPushes, CurrentPackage, Phone, PhoneVerified, KycStatus, IsVerified)
    VALUES ('nopush@batdongsan.vn', @DefaultHash, N'Phan Văn Hết Lượt (Chính chủ)', 'Seller', 1, DATEADD(DAY, -30, GETDATE()), 0, N'Thành viên thường (0 lượt)', '0933888999', 1, 'Approved', 1);
END

DECLARE @NoPushUser INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'nopush@batdongsan.vn');
IF @NoPushUser IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Listings WHERE OwnerId = @NoPushUser)
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PropertyFingerprint)
    VALUES (N'Bán Nhà Riêng 4 Tầng Ngõ 385 Hoàng Hoa Thám Ba Đình',
            N'Nhà xây kiên cố 4 tầng, ngõ thông thoáng, khu dân trí cao yên tĩnh, gần công viên Bách Thảo. Sổ đỏ vuông vắn.',
            4800000000, 48, 3, 3, N'385 Hoàng Hoa Thám, Liễu Giai', N'Hà Nội', N'Ba Đình', N'Tây Bắc',
            'Sale', 'Approved', @NoPushUser, DATEADD(DAY, -8, GETDATE()), DATEADD(DAY, -8, GETDATE()),
            'https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600596542815-ffad4c1539a9?auto=format&fit=crop&w=1200&q=80',
            88, 0, 1, 'nopush001fingerprint1234567890abcdef1234567890abcdef1234567890a');
END

-- 3. Bổ sung 2 tin đăng có PriorityTime ở quá khứ (đã hết hạn VIP) để test logic xếp thứ tự ưu tiên
IF @SellerUser IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Listings WHERE Title LIKE N'%[HẾT VIP] Bán Nhà mặt ngõ%')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint)
    VALUES (N'[HẾT VIP] Bán Nhà mặt ngõ ô tô tránh phố Hoàng Mai 55m2',
            N'Nhà mặt ngõ rộng kinh doanh tốt, ô tô tránh nhau thoải mái, trước đây từng đẩy tin VIP nhưng nay đã hết hạn ưu tiên.',
            5600000000, 55, 4, 3, N'126 Phố Hoàng Mai, Hoàng Văn Thụ', N'Hà Nội', N'Hoàng Mai', N'Đông Bắc',
            'Sale', 'Approved', @SellerUser, DATEADD(DAY, -25, GETDATE()), DATEADD(DAY, -15, GETDATE()),
            'https://images.unsplash.com/photo-1512917774080-9991f1c4c750?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1613490493576-7fde63acd811?auto=format&fit=crop&w=1200&q=80',
            412, 1, 1, DATEADD(DAY, -15, GETDATE()), 'expvip001fingerprint1234567890abcdef1234567890abcdef1234567890b');
END

IF @LandlordUser IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Listings WHERE Title LIKE N'%[HẾT VIP] Cho thuê Shophouse%')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint)
    VALUES (N'[HẾT VIP] Cho thuê Shophouse chân đế Vincom Plaza Lê Thánh Tông',
            N'Mặt bằng tầng trệt Shophouse vị trí cực đẹp đối diện trung tâm thương mại Vincom Plaza, đã hết hạn gói VIP 7 ngày trước.',
            35000000, 90, 0, 2, N'Số 1 Lê Thánh Tông, Máy Tơ', N'Hải Phòng', N'Ngô Quyền', N'Tây Nam',
            'Rent', 'Approved', @LandlordUser, DATEADD(DAY, -20, GETDATE()), DATEADD(DAY, -7, GETDATE()),
            'https://images.unsplash.com/photo-1582407947304-fd86f028f716?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1577495508048-b635879837f1?auto=format&fit=crop&w=1200&q=80',
            295, 1, 1, DATEADD(DAY, -7, GETDATE()), 'expvip002fingerprint1234567890abcdef1234567890abcdef1234567890c');
END

-- 4. Bổ sung các tin ranh giới mức giá & diện tích & đủ 8 hướng nhà để bộ lọc đa tiêu chí luôn có kết quả
IF @SellerUser IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Listings WHERE Title LIKE N'%Căn hộ Studio Vinhomes Smart City phân khu The Sakura%')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint)
    VALUES 
    -- Giá < 2 tỷ, DT < 50m2, Hướng Đông
    (N'Bán Căn hộ Studio Vinhomes Smart City phân khu The Sakura',
     N'Căn hộ Studio thiết kế thông minh kiểu Nhật, giá rẻ dưới 2 tỷ thích hợp cho người độc thân hoặc đầu tư cho thuê dòng tiền ổn định.',
     1450000000, 32, 1, 1, N'Đại lộ Thăng Long, Tây Mỗ', N'Hà Nội', N'Nam Từ Liêm', N'Đông',
     'Sale', 'Approved', @SellerUser, DATEADD(DAY, -3, GETDATE()), DATEADD(DAY, -3, GETDATE()),
     'https://images.unsplash.com/photo-1522708323590-d24dbb6b0267?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?auto=format&fit=crop&w=1200&q=80',
     165, 0, 1, NULL, 'edge001fingerprint1234567890abcdef1234567890abcdef1234567890d'),

    -- Giá < 2 tỷ, DT < 50m2, Hướng Bắc
    (N'Bán Đất thổ cư phân lô ô tô đỗ cửa xã Tiên Dương Đông Anh',
     N'Lô đất vuông vắn 45m2 mặt tiền 4.2m ngõ thông ô tô, gần cầu Nhật Tân sang nội thành chỉ 10 phút. Sổ đỏ trao tay giá dưới 2 tỷ.',
     1850000000, 45, 0, 0, N'Xã Tiên Dương', N'Hà Nội', N'Đông Anh', N'Bắc',
     'Sale', 'Approved', @SellerUser, DATEADD(DAY, -4, GETDATE()), DATEADD(DAY, -4, GETDATE()),
     'https://images.unsplash.com/photo-1500382017468-9049fed747ef?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1628744448840-55bdb2497bd4?auto=format&fit=crop&w=1200&q=80',
     198, 0, 1, NULL, 'edge002fingerprint1234567890abcdef1234567890abcdef1234567890e'),

    -- Giá 2 - 5 tỷ, DT < 50m2, Hướng Nam
    (N'Bán Căn hộ 1PN+ Vinhomes Ocean Park The Zenpark full đồ',
     N'Căn hộ 1 phòng ngủ cộng 48.5m2 nội thất cao cấp sang trọng, ban công hướng Nam cực mát mẻ đón gió view nội khu Nhật Bản.',
     2650000000, 48.5, 1, 1, N'KĐT Vinhomes Ocean Park, Đa Tốn', N'Hà Nội', N'Gia Lâm', N'Nam',
     'Sale', 'Approved', @SellerUser, DATEADD(DAY, -5, GETDATE()), DATEADD(DAY, -5, GETDATE()),
     'https://images.unsplash.com/photo-1560448204-e02f11c3d0e2?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1545324418-cc1a3fa10c00?auto=format&fit=crop&w=1200&q=80',
     220, 0, 1, NULL, 'edge003fingerprint1234567890abcdef1234567890abcdef1234567890f'),

    -- Giá 2 - 5 tỷ, DT < 50m2, Hướng Tây
    (N'Bán Nhà phố 4 tầng ngõ Khương Đình Thanh Xuân',
     N'Nhà xây 4 tầng chắc chắn, diện tích 42m2, cách ngã tư Sở 500m, tiện ích trường chợ ngập tràn, giá bán nhanh 4.6 tỷ.',
     4600000000, 42, 3, 3, N'Ngõ 460 Khương Đình, Hạ Đình', N'Hà Nội', N'Thanh Xuân', N'Tây',
     'Sale', 'Approved', @SellerUser, DATEADD(DAY, -6, GETDATE()), DATEADD(DAY, -6, GETDATE()),
     'https://images.unsplash.com/photo-1580587771525-78b9dba3b914?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1512917774080-9991f1c4c750?auto=format&fit=crop&w=1200&q=80',
     285, 0, 1, NULL, 'edge004fingerprint1234567890abcdef1234567890abcdef12345678901');
END

IF @AgentUser IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Listings WHERE Title LIKE N'%Căn hộ 3PN The Matrix One Mễ Trì%')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint)
    VALUES
    -- Giá 5 - 10 tỷ, DT 50 - 100m2+, Hướng Tây Nam
    (N'Bán Căn hộ 3PN The Matrix One Mễ Trì view đường đua F1',
     N'Căn góc 3 phòng ngủ 112m2 tầng cao, ban công Tây Nam ngắm trọn công viên hồ điều hòa và cung đường đua F1 Mỹ Đình.',
     8200000000, 112, 3, 2, N'Đường Lê Quang Đạo, Mễ Trì', N'Hà Nội', N'Nam Từ Liêm', N'Tây Nam',
     'Sale', 'Approved', @AgentUser, DATEADD(DAY, -2, GETDATE()), DATEADD(DAY, -2, GETDATE()),
     'https://images.unsplash.com/photo-1600607687939-ce8a6c25118c?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600566753376-12c8ab7fb75b?auto=format&fit=crop&w=1200&q=80',
     340, 1, 1, DATEADD(DAY, 8, GETDATE()), 'edge005fingerprint1234567890abcdef1234567890abcdef12345678902'),

    -- Giá > 20 tỷ, DT 100 - 200m2, Hướng Đông Bắc
    (N'Bán Nhà mặt phố Triệu Việt Vương Hai Bà Trưng kinh doanh sầm uất',
     N'Vị trí đắc địa phố cổ kinh doanh cafe thời trang ngày đêm, vỉa hè rộng 4m, sổ đỏ lâu dài pháp lý minh bạch chuẩn giao dịch.',
     26500000000, 115, 5, 4, N'Phố Triệu Việt Vương, Bùi Thị Xuân', N'Hà Nội', N'Hai Bà Trưng', N'Đông Bắc',
     'Sale', 'Approved', @AgentUser, DATEADD(DAY, -1, GETDATE()), DATEADD(DAY, -1, GETDATE()),
     'https://images.unsplash.com/photo-1577495508048-b635879837f1?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80',
     520, 1, 1, DATEADD(DAY, 12, GETDATE()), 'edge006fingerprint1234567890abcdef1234567890abcdef12345678903'),

    -- Giá > 20 tỷ, DT > 200m2 (450m2), Hướng Đông Nam
    (N'Bán Dinh thự ven sông Thảo Điền Quận 2 hồ bơi riêng biệt lập',
     N'Dinh thự phong cách Địa Trung Hải ven sông Sài Gòn, sân vườn rộng 450m2 hồ bơi riêng, an ninh khép kín đẳng cấp giới thượng lưu.',
     45000000000, 450, 6, 7, N'Đường Nguyễn Văn Hưởng, Thảo Điền', N'Hồ Chí Minh', N'Thành phố Thủ Đức', N'Đông Nam',
     'Sale', 'Approved', @AgentUser, DATEADD(DAY, -7, GETDATE()), DATEADD(DAY, -7, GETDATE()),
     'https://images.unsplash.com/photo-1600596542815-ffad4c1539a9?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600585154526-990dced4db0d?auto=format&fit=crop&w=1200&q=80',
     650, 1, 1, DATEADD(DAY, 15, GETDATE()), 'edge007fingerprint1234567890abcdef1234567890abcdef12345678904');
END

-- 5. Cho thuê các phân khúc đa dạng (Dưới 5 triệu, 5-10 triệu, 10-20 triệu, trên 20 triệu)
IF @LandlordUser IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Listings WHERE Title LIKE N'%Cho thuê Căn hộ Mini Studio khép kín ngõ Cầu Giấy%')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, IsVerified, PriorityTime, PropertyFingerprint)
    VALUES
    -- Thuê < 5 triệu (3.8 tr/tháng)
    (N'Cho thuê Căn hộ Mini Studio khép kín ngõ Cầu Giấy',
     N'Phòng Studio khép kín đầy đủ giường tủ điều hòa nóng lạnh, giờ giấc tự do không chung chủ, bảo vệ 24/7 giá 3.8 triệu/tháng.',
     3800000, 28, 1, 1, N'Ngõ 165 Cầu Giấy, Dịch Vọng', N'Hà Nội', N'Cầu Giấy', N'Đông',
     'Rent', 'Approved', @LandlordUser, DATEADD(DAY, -3, GETDATE()), DATEADD(DAY, -3, GETDATE()),
     'https://images.unsplash.com/photo-1522708323590-d24dbb6b0267?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?auto=format&fit=crop&w=1200&q=80',
     210, 0, 1, NULL, 'edge008fingerprint1234567890abcdef1234567890abcdef12345678905'),

    -- Thuê 5 - 10 triệu (7.5 tr/tháng)
    (N'Cho thuê Căn hộ 1PN Vinhomes Smart City đầy đủ đồ',
     N'Căn 1 phòng ngủ 43m2 trang bị full nội thất hiện đại, vào ở ngay, miễn phí tiện ích công viên biển nhân tạo Vincom.',
     7500000, 43, 1, 1, N'KĐT Vinhomes Smart City, Tây Mỗ', N'Hà Nội', N'Nam Từ Liêm', N'Nam',
     'Rent', 'Approved', @LandlordUser, DATEADD(DAY, -4, GETDATE()), DATEADD(DAY, -4, GETDATE()),
     'https://images.unsplash.com/photo-1560448204-e02f11c3d0e2?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1545324418-cc1a3fa10c00?auto=format&fit=crop&w=1200&q=80',
     245, 0, 1, NULL, 'edge009fingerprint1234567890abcdef1234567890abcdef12345678906'),

    -- Thuê 10 - 20 triệu (16 tr/tháng)
    (N'Cho thuê Căn hộ 2PN Sunrise City Quận 7 view hồ bơi',
     N'Căn 2 phòng ngủ 76m2 tầng trung tháp V Sunrise City đối diện Lotte Mart, view hồ bơi và thành phố lung linh về đêm.',
     16000000, 76, 2, 2, N'23 Nguyễn Hữu Thọ, Tân Hưng', N'Hồ Chí Minh', N'Quận 7', N'Bắc',
     'Rent', 'Approved', @LandlordUser, DATEADD(DAY, -2, GETDATE()), DATEADD(DAY, -2, GETDATE()),
     'https://images.unsplash.com/photo-1512917774080-9991f1c4c750?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1613490493576-7fde63acd811?auto=format&fit=crop&w=1200&q=80',
     280, 0, 1, NULL, 'edge010fingerprint1234567890abcdef1234567890abcdef12345678907'),

    -- Thuê > 20 triệu (55 tr/tháng)
    (N'Cho thuê Biệt thự Ciputra Tây Hồ có sân vườn rộng thoáng',
     N'Biệt thự khu C Ciputra diện tích 220m2 sân vườn rộng, 4 phòng ngủ sang trọng, cộng đồng cư dân quốc tế văn minh.',
     55000000, 220, 4, 4, N'KĐT Ciputra, Xuân Đỉnh', N'Hà Nội', N'Bắc Từ Liêm', N'Tây Bắc',
     'Rent', 'Approved', @LandlordUser, DATEADD(DAY, -1, GETDATE()), DATEADD(DAY, -1, GETDATE()),
     'https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600596542815-ffad4c1539a9?auto=format&fit=crop&w=1200&q=80',
     360, 1, 1, DATEADD(DAY, 10, GETDATE()), 'edge011fingerprint1234567890abcdef1234567890abcdef12345678908');
END
GO

PRINT N'====================================================================';
PRINT N'>>> CẬP NHẬT DATABASE THÀNH CÔNG VÀ NẠP ĐẦY ĐỦ DATA 100%!';
PRINT N'====================================================================';
GO


-- =========================================================================
-- BỘ LỆNH ĐỒNG BỘ CHUẨN HÓA FONT CHỮ TIẾNG VIỆT & HÌNH ẢNH TOÀN BỘ DỮ LIỆU
-- (Tự động sửa triệt để lỗi hiển thị font hoặc ký tự lạ khi mở script trên SSMS)
-- =========================================================================
-- Đồng bộ thông tin đầy đủ (Họ tên, SĐT, Xác thực KYC, Gói dịch vụ, Lượt đẩy tin) cho tất cả tài khoản mẫu
UPDATE Users SET FullName = N'Quản trị viên Hệ thống', CurrentPackage = N'Hội viên Cao cấp', RemainingPushes = 99, Phone = '0900000000', PhoneVerified = 1, KycStatus = 'Approved', IsVerified = 1 WHERE Email = 'admin@batdongsan.vn';
UPDATE Users SET FullName = N'Nguyễn Văn Bán (Chính chủ)', CurrentPackage = N'Hội viên Tiêu chuẩn', RemainingPushes = 10, Phone = '0912345678', PhoneVerified = 1, KycStatus = 'Approved', IsVerified = 1 WHERE Email = 'seller@batdongsan.vn';
UPDATE Users SET FullName = N'Lê Thị Cho Thuê Nhà', CurrentPackage = N'Hội viên Tiêu chuẩn', RemainingPushes = 8, Phone = '0987654321', PhoneVerified = 1, KycStatus = 'Approved', IsVerified = 1 WHERE Email = 'landlord@batdongsan.vn';
UPDATE Users SET FullName = N'Lê Hoàng Môi Giới BĐS', CurrentPackage = N'Hội viên Cao cấp', RemainingPushes = 25, Phone = '0909999888', PhoneVerified = 1, KycStatus = 'Approved', IsVerified = 1 WHERE Email = 'agent@batdongsan.vn';
UPDATE Users SET FullName = N'Vũ Đình Cường (Chủ biệt thự)', CurrentPackage = N'Gói Chính chủ 10 lượt (Vĩnh viễn)', RemainingPushes = 10, Phone = '0977888999', PhoneVerified = 1, KycStatus = 'Approved', IsVerified = 1 WHERE Email = 'owner10@batdongsan.vn';
UPDATE Users SET FullName = N'Phan Văn Nam (Chủ nhà)', CurrentPackage = N'Gói Cuối tuần vàng (4 lượt)', RemainingPushes = 4, Phone = '0966555444', PhoneVerified = 1, KycStatus = 'Approved', IsVerified = 1 WHERE Email = 'weekend@batdongsan.vn';
UPDATE Users SET FullName = N'Hoàng Thị Mai (Chủ căn hộ)', CurrentPackage = N'Combo Bán nhanh 3 lượt', RemainingPushes = 3, Phone = '0944333222', PhoneVerified = 1, KycStatus = 'Approved', IsVerified = 1 WHERE Email = 'quick3@batdongsan.vn';
UPDATE Users SET FullName = N'Đỗ Đức Toàn (Chính chủ)', CurrentPackage = N'Đẩy tin lẻ 1 lượt', RemainingPushes = 1, Phone = '0933222111', PhoneVerified = 1, KycStatus = 'Approved', IsVerified = 1 WHERE Email = 'single@batdongsan.vn';
UPDATE Users SET FullName = N'Phạm Khách Mua', CurrentPackage = N'Thành viên thường', RemainingPushes = 0, Phone = '0988111222', PhoneVerified = 1, KycStatus = 'Pending', PendingRoles = 'Seller', IsVerified = 0 WHERE Email = 'buyer@batdongsan.vn';
UPDATE Users SET FullName = N'Vũ Khách Thuê Nhà', CurrentPackage = N'Thành viên thường', RemainingPushes = 0, Phone = '0903222333', PhoneVerified = 1, KycStatus = 'None', IsVerified = 0 WHERE Email = 'tenant@batdongsan.vn';
UPDATE Users SET FullName = N'Trần Văn Từ Chối KYC', CurrentPackage = N'Thành viên thường', RemainingPushes = 0, Phone = '0912345999', PhoneVerified = 1, KycStatus = 'Rejected', KycRejectReason = N'Ảnh chụp CCCD mặt trước bị mờ góc và lóa sáng, không đọc được số thẻ. Vui lòng chụp lại rõ nét cả 2 mặt và gửi lại hồ sơ.', IsVerified = 0 WHERE Email = 'kyc_rejected@batdongsan.vn';
UPDATE Users SET FullName = N'Phan Văn Hết Lượt (Chính chủ)', CurrentPackage = N'Thành viên thường (0 lượt)', RemainingPushes = 0, Phone = '0933888999', PhoneVerified = 1, KycStatus = 'Approved', IsVerified = 1 WHERE Email = 'nopush@batdongsan.vn';

-- Sửa lỗi Hướng nhà có ký tự lạ do font cũ
-- Chuẩn hóa Hướng nhà nếu còn trống
UPDATE Listings SET Direction = N'Đông Nam' WHERE Direction IS NULL OR Direction = '';

-- Cập nhật hình ảnh thực tế chất lượng cao cho các tin đăng bị trống ảnh
UPDATE Listings 
SET ImageUrls = 'https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=800&q=80,https://images.unsplash.com/photo-1600596542815-ffad4c1539a9?auto=format&fit=crop&w=800&q=80' 
WHERE ImageUrls IS NULL OR ImageUrls = '' OR ImageUrls = ' ';
GO

-- =========================================================================
-- BẢNG PACKAGETRANSACTIONS (LỊCH SỬ MUA GÓI DỊCH VỤ & XUẤT HÓA ĐƠN)
-- =========================================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'PackageTransactions')
BEGIN
    CREATE TABLE PackageTransactions (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        TransactionCode NVARCHAR(50) NOT NULL,
        UserId INT NULL,
        UserName NVARCHAR(150) NOT NULL,
        UserEmail NVARCHAR(150) NOT NULL,
        UserPhone NVARCHAR(50) NULL,
        PackageId NVARCHAR(50) NOT NULL,
        PackageName NVARCHAR(200) NOT NULL,
        AddedPushes INT NOT NULL DEFAULT 0,
        Amount BIGINT NOT NULL DEFAULT 0,
        PaymentMethod NVARCHAR(100) NOT NULL DEFAULT N'VNPAY QR',
        CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE(),
        Status NVARCHAR(50) NOT NULL DEFAULT N'Thành công',
        IsRetail BIT NOT NULL DEFAULT 0
    );
END
GO

DECLARE @TxnSellerId INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'seller@batdongsan.vn');
DECLARE @TxnLandlordId INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'landlord@batdongsan.vn');
DECLARE @TxnAgentId INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'agent@batdongsan.vn');
DECLARE @TxnOwner10Id INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'owner10@batdongsan.vn');
DECLARE @TxnWeekendId INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'weekend@batdongsan.vn');
DECLARE @TxnQuick3Id INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'quick3@batdongsan.vn');
DECLARE @TxnSingleId INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'single@batdongsan.vn');

IF NOT EXISTS (SELECT 1 FROM PackageTransactions WHERE TransactionCode = 'PAY-2099')
BEGIN
    INSERT INTO PackageTransactions (TransactionCode, UserId, UserName, UserEmail, UserPhone, PackageId, PackageName, AddedPushes, Amount, PaymentMethod, CreatedAt, Status, IsRetail)
    VALUES
    ('PAY-2099', @TxnSellerId, N'Nguyễn Văn Bán (Chính chủ)', 'seller@batdongsan.vn', '0912345678', 'push_owner_10', N'Gói Chính chủ 10 lượt (Vĩnh viễn)', 10, 99000, N'VNPAY QR', DATEADD(MINUTE, -35, GETDATE()), N'Thành công', 1),
    ('PAY-2098', @TxnOwner10Id, N'Vũ Đình Cường (Chủ biệt thự)', 'owner10@batdongsan.vn', '0977888999', 'push_owner_10', N'Gói Chính chủ 10 lượt (Vĩnh viễn)', 10, 99000, N'Ví MoMo', DATEADD(HOUR, -2, GETDATE()), N'Thành công', 1),
    ('PAY-2088', @TxnAgentId, N'Lê Hoàng Môi Giới BĐS', 'agent@batdongsan.vn', '0909999888', 'premium', N'Hội viên Cao cấp', 50, 2200000, N'VNPAY QR', DATEADD(HOUR, -5, GETDATE()), N'Thành công', 0),
    ('PAY-2075', NULL, N'Trần Thanh Phong (Sàn CenLand)', 'phong.tran@cenland.vn', '0905112233', 'standard', N'Hội viên Tiêu chuẩn', 30, 1267000, N'Chuyển khoản VietQR', DATEADD(HOUR, -11, GETDATE()), N'Thành công', 0),
    ('PAY-2065', @TxnSellerId, N'Nguyễn Văn Bán (Chính chủ)', 'seller@batdongsan.vn', '0912345678', 'standard', N'Hội viên Tiêu chuẩn', 30, 1267000, N'Ví MoMo', DATEADD(HOUR, -18, GETDATE()), N'Thành công', 0),
    ('PAY-2055', NULL, N'Hoàng Thị Kim Liên', 'lien.kimhoang@gmail.com', '0938112244', 'push_weekend', N'Gói Cuối tuần vàng (4 lượt)', 4, 49000, N'VNPAY QR', DATEADD(HOUR, -23, GETDATE()), N'Thành công', 1),
    ('PAY-2049', @TxnWeekendId, N'Phan Văn Nam (Chủ nhà)', 'weekend@batdongsan.vn', '0966555444', 'push_weekend', N'Gói Cuối tuần vàng (4 lượt)', 4, 49000, N'Ví MoMo', DATEADD(HOUR, -28, GETDATE()), N'Thành công', 1),
    ('PAY-2042', @TxnLandlordId, N'Lê Thị Cho Thuê Nhà', 'landlord@batdongsan.vn', '0987654321', 'basic', N'Hội viên Cơ bản', 15, 467000, N'Chuyển khoản VietQR', DATEADD(HOUR, -33, GETDATE()), N'Thành công', 0),
    ('PAY-2039', @TxnQuick3Id, N'Hoàng Thị Mai (Chủ căn hộ)', 'quick3@batdongsan.vn', '0944333222', 'push_quick_3', N'Combo Bán nhanh 3 lượt', 3, 39000, N'VNPAY QR', DATEADD(DAY, -2, GETDATE()), N'Thành công', 1),
    ('PAY-2038', @TxnAgentId, N'Lê Hoàng Môi Giới BĐS', 'agent@batdongsan.vn', '0909999888', 'push_quick_3', N'Combo Bán nhanh 3 lượt', 3, 39000, N'Chuyển khoản VietQR', DATEADD(HOUR, -55, GETDATE()), N'Thành công', 1),
    ('PAY-2035', NULL, N'Ngô Bảo Long (Môi giới Thủ Đức)', 'long.ngo@thuduc-land.com', '0919887766', 'standard', N'Hội viên Tiêu chuẩn', 30, 1267000, N'VNPAY QR', DATEADD(DAY, -3, GETDATE()), N'Thành công', 0),
    ('PAY-2025', NULL, N'Đinh Gia Huy (Chủ liền kề)', 'huy.dinhgia@gmail.com', '0977112200', 'push_owner_10', N'Gói Chính chủ 10 lượt (Vĩnh viễn)', 10, 99000, N'Ví MoMo', DATEADD(HOUR, -82, GETDATE()), N'Thành công', 1),
    ('PAY-2020', NULL, N'Nguyễn Minh Châu', 'chau.nguyen@vinhomes.vn', '0908334455', 'premium', N'Hội viên Cao cấp', 50, 2200000, N'Chuyển khoản VietQR', DATEADD(DAY, -4, GETDATE()), N'Thành công', 0),
    ('PAY-2015', @TxnSingleId, N'Đỗ Đức Toàn (Chính chủ)', 'single@batdongsan.vn', '0933222111', 'push_single', N'Đẩy tin lẻ 1 lượt', 1, 15000, N'Chuyển khoản VietQR', DATEADD(HOUR, -101, GETDATE()), N'Thành công', 1),
    ('PAY-2010', NULL, N'Bùi Thu Trang', 'trang.buithu@gmail.com', '0988776655', 'push_single', N'Đẩy tin lẻ 1 lượt', 1, 15000, N'Ví MoMo', DATEADD(DAY, -5, GETDATE()), N'Thành công', 1),
    ('PAY-2005', NULL, N'Võ Thành Đạt', 'dat.vothanh@gmail.com', '0911223344', 'basic', N'Hội viên Cơ bản', 15, 467000, N'VNPAY QR', DATEADD(DAY, -6, GETDATE()), N'Thành công', 0);
END
GO

-- =========================================================================
-- BỔ SUNG TIN ĐĂNG MẪU HẸN GIỜ ĐĂNG (CHỜ ADMIN DUYỆT & ĐÃ DUYỆT CHỜ GIỜ)
-- =========================================================================
DECLARE @SchedSellerId INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'seller@batdongsan.vn');
DECLARE @SchedLandlordId INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'landlord@batdongsan.vn');
DECLARE @SchedAgentId INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'agent@batdongsan.vn');

IF @SchedSellerId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Listings WHERE Title LIKE N'%(Hẹn giờ đăng)%' OR Title LIKE N'%(Đã duyệt hẹn giờ)%')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, VipTier, IsVerified, PriorityTime, ScheduledAt, DisplayDays, ExpiresAt)
    VALUES
    (N'Bán Penthouse Duplex The River Thủ Thiêm view sông trực diện (Hẹn giờ đăng)',
     N'Căn hộ Penthouse 2 tầng bàn giao hoàn thiện nội thất châu Âu, sân vườn riêng ngắm trọn sông Sài Gòn và trung tâm Quận 1. Đã có sổ hồng chính chủ.',
     42000000000, 265, 4, 4, N'Đại lộ Vòng Cung, Khu đô thị Thủ Thiêm', N'TP. Hồ Chí Minh', N'TP. Thủ Đức', N'Đông Nam',
     'Sale', 'Pending', @SchedSellerId, GETUTCDATE(), GETUTCDATE(),
     'https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80',
     0, 1, 3, 0, DATEADD(HOUR, 2, GETUTCDATE()), DATEADD(HOUR, 2, GETUTCDATE()), 30, DATEADD(DAY, 30, DATEADD(HOUR, 2, GETUTCDATE()))),

    (N'Bán Biệt thự đơn lập khu compound Thảo Điền có hồ bơi riêng (Hẹn giờ đăng)',
     N'Biệt thự 3 tầng thiết kế hiện đại, sân vườn cây xanh thoáng mát, an ninh khép kín 24/7, gần trường quốc tế BIS. Thương lượng trực tiếp với chủ nhà.',
     58000000000, 350, 5, 6, N'189 Nguyễn Văn Hưởng, Phường Thảo Điền', N'TP. Hồ Chí Minh', N'TP. Thủ Đức', N'Nam',
     'Sale', 'Pending', ISNULL(@SchedAgentId, @SchedSellerId), GETUTCDATE(), GETUTCDATE(),
     'https://images.unsplash.com/photo-1613490493576-7fde63acd811?auto=format&fit=crop&w=1200&q=80',
     0, 1, 2, 0, DATEADD(HOUR, 5, GETUTCDATE()), DATEADD(HOUR, 5, GETUTCDATE()), 15, DATEADD(DAY, 15, DATEADD(HOUR, 5, GETUTCDATE()))),

    (N'Cho thuê mặt bằng góc 2 mặt tiền Nguyễn Trãi kinh doanh sầm uất (Hẹn giờ đăng)',
     N'Mặt bằng tầng 1 thông sàn diện tích rộng, vỉa hè 6m để xe thoải mái, phù hợp showroom, ngân hàng, nhà hàng cao cấp hoặc chuỗi cafe thương hiệu.',
     65000000, 140, 0, 2, N'312 Nguyễn Trãi, Phường Thượng Đình', N'Hà Nội', N'Thanh Xuân', N'Đông Bắc',
     'Rent', 'Pending', ISNULL(@SchedLandlordId, @SchedSellerId), GETUTCDATE(), GETUTCDATE(),
     'https://images.unsplash.com/photo-1497366216548-37526070297c?auto=format&fit=crop&w=1200&q=80',
     0, 0, 0, 0, NULL, DATEADD(DAY, 1, GETUTCDATE()), 0, NULL),

    (N'Bán Căn hộ 3PN Masteri West Heights Smart City full nội thất cao cấp (Đã duyệt hẹn giờ)',
     N'Căn góc 3 phòng ngủ view công viên trung tâm, đã kiểm duyệt trước và hẹn giờ vàng tự động công khai lên hệ thống sàn.',
     5400000000, 89, 3, 2, N'KĐT Vinhomes Smart City, Phường Tây Mỗ', N'Hà Nội', N'Nam Từ Liêm', N'Đông Nam',
     'Sale', 'Approved', ISNULL(@SchedAgentId, @SchedSellerId), GETUTCDATE(), GETUTCDATE(),
     'https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?auto=format&fit=crop&w=1200&q=80',
     0, 1, 1, 1, DATEADD(HOUR, 3, GETUTCDATE()), DATEADD(HOUR, 3, GETUTCDATE()), 60, DATEADD(DAY, 60, DATEADD(HOUR, 3, GETUTCDATE())));
END
GO

-- =========================================================================
-- PHẦN 13: CHUẨN HÓA TOÀN DIỆN CSDL, RÀNG BUỘC 1 CCCD = 1 TÀI KHOẢN & BỔ SUNG ĐỦ MỌI TRẠNG THÁI
-- =========================================================================

-- 13.1 Chuẩn hóa toàn bộ Leads.Status về đúng enum hợp lệ & xóa bản ghi mồ côi
UPDATE Leads SET Status = 'NEW' WHERE UPPER(Status) = 'NEW';
UPDATE Leads SET Status = 'CONSULTING' WHERE UPPER(Status) IN ('CONTACTED', 'CONSULTING');
UPDATE Leads SET Status = 'DEALT' WHERE UPPER(Status) IN ('COMPLETED', 'DEALT');
UPDATE Leads SET Status = 'CANCELED' WHERE UPPER(Status) IN ('CANCELLED', 'CANCELED');

DELETE FROM Leads WHERE ListingId NOT IN (SELECT Id FROM Listings);
DELETE FROM Reports WHERE ListingId NOT IN (SELECT Id FROM Listings);

-- 13.2 Xóa tin test E2E rác và tin hẹn giờ bị nhân bản (giữ bản mới nhất cho mỗi tiêu đề hẹn giờ)
DELETE FROM Leads WHERE ListingId IN (SELECT Id FROM Listings WHERE Title LIKE N'%E2E Test%');
DELETE FROM Reports WHERE ListingId IN (SELECT Id FROM Listings WHERE Title LIKE N'%E2E Test%');
DELETE FROM Listings WHERE Title LIKE N'%E2E Test%';

;WITH DupSched AS (
    SELECT Id, ROW_NUMBER() OVER (PARTITION BY Title ORDER BY Id DESC) AS rn
    FROM Listings
    WHERE Title LIKE N'%(Hẹn giờ đăng)%' OR Title LIKE N'%(Đã duyệt hẹn giờ)%'
)
DELETE FROM Listings WHERE Id IN (SELECT Id FROM DupSched WHERE rn > 1);

-- 13.3 Bổ sung các tài khoản kiểm thử còn thiếu (Hết lượt đẩy, KYC bị từ chối, 2 KYC chờ duyệt mới)
DECLARE @SeedHash NVARCHAR(MAX) = (SELECT TOP 1 PasswordHash FROM Users WHERE Email = 'seller@batdongsan.vn');
IF @SeedHash IS NULL SET @SeedHash = '$2a$11$W0eN5lQ.X21Q93J3A/A15O5G0o/4jN8iG1T8bX/3K7vR6nN1F7k/O';

IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'nopush@batdongsan.vn')
    INSERT INTO Users (Email, PasswordHash, FullName, Role, IsActive, CreatedAt, RemainingPushes, CurrentPackage, Phone, PhoneVerified, KycStatus, IsVerified, IdCardNumber, WalletBalance, PromoBalance, Gender, Nationality, Location, Bio)
    VALUES ('nopush@batdongsan.vn', @SeedHash, N'Phan Văn Hết Lượt (Chính chủ)', 'Seller', 1, GETUTCDATE(), 0, N'Thành viên thường (0 lượt)', '0933888999', 1, 'Approved', 1, '001091000090', 150000, 0, N'Nam', N'Việt Nam', N'Quận Cầu Giấy, Hà Nội', N'Chủ nhà đang có nhu cầu bán căn hộ và nhà phố chính chủ, luôn sẵn sàng tiếp khách xem trực tiếp.');

IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'kyc_rejected@batdongsan.vn')
    INSERT INTO Users (Email, PasswordHash, FullName, Role, IsActive, CreatedAt, RemainingPushes, CurrentPackage, Phone, PhoneVerified, KycStatus, IsVerified, IdCardNumber, KycRejectReason, WalletBalance, PromoBalance, Gender, Nationality, Location)
    VALUES ('kyc_rejected@batdongsan.vn', @SeedHash, N'Trần Văn Từ Chối KYC', 'Seller', 1, GETUTCDATE(), 0, N'Thành viên thường', '0912345999', 1, 'Rejected', 0, '001092000091', N'Ảnh chụp CCCD mặt trước bị mờ góc và lóa sáng, không đọc được số thẻ. Vui lòng chụp lại rõ nét cả 2 mặt và gửi lại hồ sơ.', 0, 0, N'Nam', N'Việt Nam', N'Quận Đống Đa, Hà Nội');

IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'kyc_pending1@batdongsan.vn')
    INSERT INTO Users (Email, PasswordHash, FullName, Role, IsActive, CreatedAt, RemainingPushes, CurrentPackage, Phone, PhoneVerified, KycStatus, PendingRoles, IsVerified, IdCardNumber, WalletBalance, PromoBalance, Gender, Nationality, Location)
    VALUES ('kyc_pending1@batdongsan.vn', @SeedHash, N'Nguyễn Minh Khang (Chờ duyệt KYC)', 'Buyer', 1, GETUTCDATE(), 0, N'Thành viên thường', '0918223344', 1, 'Pending', 'Seller', 0, '001096112233', 0, 0, N'Nam', N'Việt Nam', N'Quận Nam Từ Liêm, Hà Nội');

IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'kyc_pending2@batdongsan.vn')
    INSERT INTO Users (Email, PasswordHash, FullName, Role, IsActive, CreatedAt, RemainingPushes, CurrentPackage, Phone, PhoneVerified, KycStatus, PendingRoles, IsVerified, IdCardNumber, BrokerLicenseNumber, WalletBalance, PromoBalance, Gender, Nationality, Location)
    VALUES ('kyc_pending2@batdongsan.vn', @SeedHash, N'Lê Thảo Vy (Môi giới chờ KYC)', 'Tenant', 1, GETUTCDATE(), 0, N'Thành viên thường', '0939445566', 1, 'Pending', 'Agent', 0, '079097445566', N'BĐS-HCM-2026-089', 0, 0, N'Nữ', N'Việt Nam', N'TP. Thủ Đức, TP. Hồ Chí Minh');

-- 13.4 Dọn sạch mọi số CCCD trùng lặp trên tài khoản test tự động cũ trước khi tạo Unique Index
;WITH DupCccd AS (
    SELECT Id, ROW_NUMBER() OVER (PARTITION BY IdCardNumber ORDER BY Id ASC) AS rn
    FROM Users
    WHERE IdCardNumber IS NOT NULL AND LTRIM(RTRIM(IdCardNumber)) <> ''
)
UPDATE Users
SET IdCardNumber = NULL
WHERE Id IN (SELECT Id FROM DupCccd WHERE rn > 1);

-- Chuẩn hóa thông tin đầy đủ & CCCD 12 chữ số duy nhất cho các tài khoản chính
UPDATE Users SET FullName = N'Nguyễn Văn Bán (Chính chủ)', Phone = '0912345678', PhoneVerified = 1, KycStatus = 'Approved', IsVerified = 1,
    IdCardNumber = COALESCE(NULLIF(LTRIM(RTRIM(IdCardNumber)), ''), '001085000004'),
    Gender = ISNULL(Gender, N'Nam'), Nationality = ISNULL(Nationality, N'Việt Nam'), Location = ISNULL(Location, N'Quận Long Biên, Hà Nội'),
    Bio = ISNULL(Bio, N'Chính chủ giao dịch bất động sản minh bạch pháp lý, hỗ trợ xem nhà trực tiếp tất cả các ngày trong tuần.'),
    WalletBalance = CASE WHEN WalletBalance < 500000 THEN 500000 ELSE WalletBalance END,
    PromoBalance = CASE WHEN PromoBalance <= 0 THEN 100000 ELSE PromoBalance END,
    RemainingPushes = CASE WHEN RemainingPushes < 10 THEN 20 ELSE RemainingPushes END
WHERE Email = 'seller@batdongsan.vn';

UPDATE Users SET FullName = N'Lê Thị Cho Thuê Nhà', Phone = '0987654321', PhoneVerified = 1, KycStatus = 'Approved', IsVerified = 1,
    IdCardNumber = COALESCE(NULLIF(LTRIM(RTRIM(IdCardNumber)), ''), '079088000005'),
    Gender = ISNULL(Gender, N'Nữ'), Nationality = ISNULL(Nationality, N'Việt Nam'), Location = ISNULL(Location, N'Quận Bình Thạnh, TP. Hồ Chí Minh'),
    Bio = ISNULL(Bio, N'Chủ sở hữu hệ thống căn hộ dịch vụ, mặt bằng và kho xưởng cho thuê dài hạn, hợp đồng rõ ràng.'),
    WalletBalance = CASE WHEN WalletBalance < 300000 THEN 350000 ELSE WalletBalance END,
    PromoBalance = CASE WHEN PromoBalance <= 0 THEN 50000 ELSE PromoBalance END,
    RemainingPushes = CASE WHEN RemainingPushes < 5 THEN 15 ELSE RemainingPushes END
WHERE Email = 'landlord@batdongsan.vn';

UPDATE Users SET FullName = N'Lê Hoàng Môi Giới BĐS', Phone = '0909999888', PhoneVerified = 1, KycStatus = 'Approved', IsVerified = 1,
    IdCardNumber = COALESCE(NULLIF(LTRIM(RTRIM(IdCardNumber)), ''), '079090000006'),
    BrokerLicenseNumber = ISNULL(BrokerLicenseNumber, N'BĐS-HCM-2024-006'),
    TaxCode = ISNULL(TaxCode, '8345129006'), TaxType = ISNULL(TaxType, N'Cá nhân'),
    Gender = ISNULL(Gender, N'Nam'), Nationality = ISNULL(Nationality, N'Việt Nam'), Location = ISNULL(Location, N'Quận 1, TP. Hồ Chí Minh'),
    Bio = ISNULL(Bio, N'Chuyên viên môi giới bất động sản cao cấp khu vực TP.HCM & Hà Nội với hơn 8 năm kinh nghiệm tư vấn pháp lý.'),
    WalletBalance = CASE WHEN WalletBalance < 500000 THEN 1200000 ELSE WalletBalance END,
    PromoBalance = CASE WHEN PromoBalance <= 0 THEN 200000 ELSE PromoBalance END,
    RemainingPushes = CASE WHEN RemainingPushes < 10 THEN 35 ELSE RemainingPushes END
WHERE Email = 'agent@batdongsan.vn';

UPDATE Users SET FullName = N'Vũ Đình Cường (Chủ biệt thự)', Phone = '0977888999', PhoneVerified = 1, KycStatus = 'Approved', IsVerified = 1,
    IdCardNumber = COALESCE(NULLIF(LTRIM(RTRIM(IdCardNumber)), ''), '001082000027')
WHERE Email = 'owner10@batdongsan.vn';

UPDATE Users SET FullName = N'Phan Văn Nam (Chủ nhà)', Phone = '0966555444', PhoneVerified = 1, KycStatus = 'Approved', IsVerified = 1,
    IdCardNumber = COALESCE(NULLIF(LTRIM(RTRIM(IdCardNumber)), ''), '001083000028')
WHERE Email = 'weekend@batdongsan.vn';

UPDATE Users SET FullName = N'Hoàng Thị Mai (Chủ căn hộ)', Phone = '0944333222', PhoneVerified = 1, KycStatus = 'Approved', IsVerified = 1,
    IdCardNumber = COALESCE(NULLIF(LTRIM(RTRIM(IdCardNumber)), ''), '001084000029')
WHERE Email = 'quick3@batdongsan.vn';

UPDATE Users SET FullName = N'Đỗ Đức Toàn (Chính chủ)', Phone = '0933222111', PhoneVerified = 1, KycStatus = 'Approved', IsVerified = 1,
    IdCardNumber = COALESCE(NULLIF(LTRIM(RTRIM(IdCardNumber)), ''), '001086000030')
WHERE Email = 'single@batdongsan.vn';

-- Tài khoản Người mua & Người thuê giữ sạch trạng thái Buyer / Tenant
UPDATE Users SET FullName = N'Phạm Khách Mua', Phone = '0988111222', PhoneVerified = 1, KycStatus = 'None', PendingRoles = NULL, IsVerified = 0, IdCardNumber = NULL, RemainingPushes = 0,
    Gender = ISNULL(Gender, N'Nam'), Nationality = ISNULL(Nationality, N'Việt Nam'), Location = ISNULL(Location, N'Quận Thanh Xuân, Hà Nội')
WHERE Email = 'buyer@batdongsan.vn';

UPDATE Users SET FullName = N'Vũ Khách Thuê Nhà', Phone = '0903222333', PhoneVerified = 1, KycStatus = 'None', PendingRoles = NULL, IsVerified = 0, IdCardNumber = NULL, RemainingPushes = 0,
    Gender = ISNULL(Gender, N'Nam'), Nationality = ISNULL(Nationality, N'Việt Nam'), Location = ISNULL(Location, N'Quận 7, TP. Hồ Chí Minh')
WHERE Email = 'tenant@batdongsan.vn';

UPDATE Users SET FullName = N'Phan Văn Hết Lượt (Chính chủ)', RemainingPushes = 0, WalletBalance = 150000, KycStatus = 'Approved', IsVerified = 1,
    IdCardNumber = COALESCE(NULLIF(LTRIM(RTRIM(IdCardNumber)), ''), '001091000090')
WHERE Email = 'nopush@batdongsan.vn';

-- 13.5 Tạo Filtered Unique Index đảm bảo 1 CCCD = 1 tài khoản ở tầng CSDL
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'UX_Users_IdCardNumber_Active' AND object_id = OBJECT_ID('Users'))
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_Users_IdCardNumber_Active
    ON Users (IdCardNumber)
    WHERE IdCardNumber IS NOT NULL AND KycStatus IN ('Approved', 'Pending');
END

-- 13.6 Đồng bộ hồ sơ KycRequests đủ cả 3 trạng thái: APPROVED, PENDING, REJECTED (không trùng CCCD)
DELETE FROM KycRequests WHERE UserId IN (SELECT Id FROM Users WHERE Email IN ('buyer@batdongsan.vn', 'tenant@batdongsan.vn')) AND Status = 'PENDING';

DECLARE @U_Seller INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'seller@batdongsan.vn');
DECLARE @U_Landlord INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'landlord@batdongsan.vn');
DECLARE @U_Agent INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'agent@batdongsan.vn');
DECLARE @U_NoPush INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'nopush@batdongsan.vn');
DECLARE @U_KycRej INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'kyc_rejected@batdongsan.vn');
DECLARE @U_KycP1 INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'kyc_pending1@batdongsan.vn');
DECLARE @U_KycP2 INT = (SELECT TOP 1 Id FROM Users WHERE Email = 'kyc_pending2@batdongsan.vn');

IF @U_Seller IS NOT NULL AND NOT EXISTS (SELECT 1 FROM KycRequests WHERE UserId = @U_Seller AND Status = 'APPROVED')
    INSERT INTO KycRequests (UserId, FullName, Phone, IdCardNumber, IdCardFront, IdCardBack, TaxCode, TaxType, RequestedRole, Status, CreatedAt, ReviewedAt)
    VALUES (@U_Seller, N'Nguyễn Văn Bán (Chính chủ)', '0912345678', '001085000004', 'https://images.unsplash.com/photo-1544717305-2782549b5136?auto=format&fit=crop&w=600&q=80', 'https://images.unsplash.com/photo-1544717305-2782549b5136?auto=format&fit=crop&w=600&q=80', '8012345678', N'Cá nhân', 'Seller', 'APPROVED', DATEADD(DAY, -15, GETUTCDATE()), DATEADD(DAY, -14, GETUTCDATE()));

IF @U_Landlord IS NOT NULL AND NOT EXISTS (SELECT 1 FROM KycRequests WHERE UserId = @U_Landlord AND Status = 'APPROVED')
    INSERT INTO KycRequests (UserId, FullName, Phone, IdCardNumber, IdCardFront, IdCardBack, TaxCode, TaxType, RequestedRole, Status, CreatedAt, ReviewedAt)
    VALUES (@U_Landlord, N'Lê Thị Cho Thuê Nhà', '0987654321', '079088000005', 'https://images.unsplash.com/photo-1544717305-2782549b5136?auto=format&fit=crop&w=600&q=80', 'https://images.unsplash.com/photo-1544717305-2782549b5136?auto=format&fit=crop&w=600&q=80', '8098765432', N'Cá nhân', 'Landlord', 'APPROVED', DATEADD(DAY, -14, GETUTCDATE()), DATEADD(DAY, -13, GETUTCDATE()));

IF @U_Agent IS NOT NULL AND NOT EXISTS (SELECT 1 FROM KycRequests WHERE UserId = @U_Agent AND Status = 'APPROVED')
    INSERT INTO KycRequests (UserId, FullName, Phone, IdCardNumber, IdCardFront, IdCardBack, TaxCode, TaxType, RequestedRole, BrokerLicenseNumber, BrokerLicenseImage, Status, CreatedAt, ReviewedAt)
    VALUES (@U_Agent, N'Lê Hoàng Môi Giới BĐS', '0909999888', '079090000006', 'https://images.unsplash.com/photo-1544717305-2782549b5136?auto=format&fit=crop&w=600&q=80', 'https://images.unsplash.com/photo-1544717305-2782549b5136?auto=format&fit=crop&w=600&q=80', '8345129006', N'Cá nhân', 'Agent', N'BĐS-HCM-2024-006', 'https://images.unsplash.com/photo-1450133064473-71024230f91b?auto=format&fit=crop&w=600&q=80', 'APPROVED', DATEADD(DAY, -12, GETUTCDATE()), DATEADD(DAY, -11, GETUTCDATE()));

IF @U_KycRej IS NOT NULL AND NOT EXISTS (SELECT 1 FROM KycRequests WHERE UserId = @U_KycRej AND Status = 'REJECTED')
    INSERT INTO KycRequests (UserId, FullName, Phone, IdCardNumber, IdCardFront, IdCardBack, TaxType, RequestedRole, Status, RejectReason, CreatedAt, ReviewedAt)
    VALUES (@U_KycRej, N'Trần Văn Từ Chối KYC', '0912345999', '001092000091', 'https://images.unsplash.com/photo-1544717305-2782549b5136?auto=format&fit=crop&w=600&q=80', 'https://images.unsplash.com/photo-1544717305-2782549b5136?auto=format&fit=crop&w=600&q=80', N'Cá nhân', 'Seller', 'REJECTED', N'Ảnh chụp CCCD mặt trước bị mờ góc và lóa sáng, không đọc được số thẻ. Vui lòng chụp lại rõ nét cả 2 mặt và gửi lại hồ sơ.', DATEADD(DAY, -3, GETUTCDATE()), DATEADD(DAY, -2, GETUTCDATE()));

IF @U_KycP1 IS NOT NULL AND NOT EXISTS (SELECT 1 FROM KycRequests WHERE UserId = @U_KycP1 AND Status = 'PENDING')
    INSERT INTO KycRequests (UserId, FullName, Phone, IdCardNumber, IdCardFront, IdCardBack, TaxCode, TaxType, RequestedRole, Status, CreatedAt)
    VALUES (@U_KycP1, N'Nguyễn Minh Khang (Chờ duyệt KYC)', '0918223344', '001096112233', 'https://images.unsplash.com/photo-1544717305-2782549b5136?auto=format&fit=crop&w=600&q=80', 'https://images.unsplash.com/photo-1544717305-2782549b5136?auto=format&fit=crop&w=600&q=80', '8412998877', N'Cá nhân', 'Seller', 'PENDING', DATEADD(HOUR, -3, GETUTCDATE()));

IF @U_KycP2 IS NOT NULL AND NOT EXISTS (SELECT 1 FROM KycRequests WHERE UserId = @U_KycP2 AND Status = 'PENDING')
    INSERT INTO KycRequests (UserId, FullName, Phone, IdCardNumber, IdCardFront, IdCardBack, TaxCode, TaxType, RequestedRole, BrokerLicenseNumber, BrokerLicenseImage, Status, CreatedAt)
    VALUES (@U_KycP2, N'Lê Thảo Vy (Môi giới chờ KYC)', '0939445566', '079097445566', 'https://images.unsplash.com/photo-1544717305-2782549b5136?auto=format&fit=crop&w=600&q=80', 'https://images.unsplash.com/photo-1544717305-2782549b5136?auto=format&fit=crop&w=600&q=80', '8499887766', N'Cá nhân', 'Agent', N'BĐS-HCM-2026-089', 'https://images.unsplash.com/photo-1450133064473-71024230f91b?auto=format&fit=crop&w=600&q=80', 'PENDING', DATEADD(HOUR, -1, GETUTCDATE()));

-- 13.7 Bổ sung đầy đủ các trạng thái Listings còn thiếu (Sold, Rented, Closed, Rejected do vi phạm, AutoPush mẫu)
IF @U_Seller IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Bán Nhà phố liền kề Vinhomes Green Bay Mễ Trì đã chốt giao dịch')
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, VipTier, IsVerified, PriorityTime, DisplayDays)
    VALUES (N'Bán Nhà phố liền kề Vinhomes Green Bay Mễ Trì đã chốt giao dịch',
            N'Nhà phố liền kề 4 tầng hoàn thiện mặt ngoài, sổ đỏ chính chủ, đã hoàn tất sang tên công chứng thành công.',
            24500000000, 112, 4, 5, N'Số 18 Hoàng Lan, KĐT Vinhomes Green Bay', N'Hà Nội', N'Nam Từ Liêm', N'Đông Nam',
            'Sale', 'Sold', @U_Seller, DATEADD(DAY, -25, GETUTCDATE()), DATEADD(DAY, -3, GETUTCDATE()),
            'https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80',
            342, 1, 2, 1, DATEADD(DAY, -10, GETUTCDATE()), 30);

IF @U_Agent IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Bán Căn hộ 3PN Empire City Thủ Thiêm view trực diện Bitexco')
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, VipTier, IsVerified, PriorityTime, DisplayDays)
    VALUES (N'Bán Căn hộ 3PN Empire City Thủ Thiêm view trực diện Bitexco',
            N'Căn góc tháp Linden 3PN full nội thất nhập khẩu, đã giao dịch chốt bán thành công qua môi giới.',
            19800000000, 148, 3, 2, N'Khu chức năng 2B, Thủ Thiêm', N'TP. Hồ Chí Minh', N'TP. Thủ Đức', N'Tây Nam',
            'Sale', 'Sold', @U_Agent, DATEADD(DAY, -20, GETUTCDATE()), DATEADD(DAY, -2, GETUTCDATE()),
            'https://images.unsplash.com/photo-1512917774080-9991f1c4c750?auto=format&fit=crop&w=1200&q=80',
            289, 1, 3, 1, DATEADD(DAY, -7, GETUTCDATE()), 30);

IF @U_Landlord IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Cho thuê Căn hộ 2PN Masteri An Phú full nội thất cao cấp')
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, VipTier, IsVerified, PriorityTime, DisplayDays)
    VALUES (N'Cho thuê Căn hộ 2PN Masteri An Phú full nội thất cao cấp',
            N'Căn hộ tầng 22 đầy đủ nội thất mới tinh, đã ký hợp đồng thuê dài hạn 2 năm thành công.',
            18500000, 72, 2, 2, N'179 Xa Lộ Hà Nội, Phường Thảo Điền', N'TP. Hồ Chí Minh', N'TP. Thủ Đức', N'Đông',
            'Rent', 'Rented', @U_Landlord, DATEADD(DAY, -18, GETUTCDATE()), DATEADD(DAY, -4, GETUTCDATE()),
            'https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?auto=format&fit=crop&w=1200&q=80',
            196, 1, 1, 1, DATEADD(DAY, -9, GETUTCDATE()), 30);

IF @U_Landlord IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Cho thuê Nhà phố liền kề Vinhomes Green Bay Mễ Trì làm văn phòng')
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, VipTier, IsVerified, DisplayDays, RejectReason)
    VALUES (N'Cho thuê Nhà phố liền kề Vinhomes Green Bay Mễ Trì làm văn phòng',
            N'Cho thuê nguyên căn 4 tầng làm trụ sở công ty hoặc showroom.',
            45000000, 112, 4, 5, N'Số 18 Hoàng Lan, KĐT Vinhomes Green Bay', N'Hà Nội', N'Nam Từ Liêm', N'Đông Nam',
            'Rent', 'Closed', @U_Landlord, DATEADD(DAY, -22, GETUTCDATE()), DATEADD(DAY, -3, GETUTCDATE()),
            'https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80',
            114, 0, 0, 1, 30, N'Hệ thống tự động đóng tin cho thuê (Closed) do bất động sản đã chốt bán thành công.');

-- Tin bị gỡ do báo cáo vi phạm (để demo thông báo báo cáo vi phạm gửi về cho Người bán)
IF @U_Seller IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Listings WHERE Title = N'Bán Căn hộ 2PN giá cắt lỗ sốc 1.2 tỷ trung tâm Quận 1 (Tin bị gỡ vi phạm)')
BEGIN
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, VipTier, IsVerified, DisplayDays, RejectReason)
    VALUES (N'Bán Căn hộ 2PN giá cắt lỗ sốc 1.2 tỷ trung tâm Quận 1 (Tin bị gỡ vi phạm)',
            N'Căn hộ trung tâm Quận 1 cần bán gấp trong tuần, liên hệ để biết giá thực tế.',
            1200000000, 68, 2, 2, N'45 Lê Lợi, Phường Bến Nghé', N'TP. Hồ Chí Minh', N'Quận 1', N'Nam',
            'Sale', 'Rejected', @U_Seller, DATEADD(DAY, -5, GETUTCDATE()), DATEADD(DAY, -1, GETUTCDATE()),
            'https://images.unsplash.com/photo-1522708323590-d24dbb6b0267?auto=format&fit=crop&w=1200&q=80',
            74, 0, 0, 0, 15, N'Tin bị gỡ do báo cáo vi phạm (Sai lệch giá bán thực tế) — Ghi chú QTV: Giá niêm yết 1.2 tỷ sai lệch nghiêm trọng so với giá báo khi liên hệ (7.5 tỷ). Vui lòng chỉnh sửa đúng giá thực tế trước khi gửi duyệt lại.');

    DECLARE @ViolListingId INT = SCOPE_IDENTITY();
    INSERT INTO Reports (ListingId, Reason, Details, ReporterName, ReporterPhone, Status, CreatedAt)
    VALUES (@ViolListingId, N'Sai lệch giá bán thực tế', N'Tin đăng ghi 1.2 tỷ nhưng khi gọi hỏi thì báo 7.5 tỷ, cố tình câu view sai sự thật.', N'Nguyễn Quốc Bảo', '0905123789', 'Resolved', DATEADD(DAY, -2, GETUTCDATE()));
END

-- Tin của tài khoản nopush@batdongsan.vn (để test đẩy tin khi hết lượt -> trừ 15.000đ Ví)
IF @U_NoPush IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Listings WHERE OwnerId = @U_NoPush)
    INSERT INTO Listings (Title, Description, Price, Area, Bedrooms, Bathrooms, Address, City, District, Direction, Type, Status, OwnerId, CreatedAt, UpdatedAt, ImageUrls, ViewCount, IsVip, VipTier, IsVerified, PriorityTime, DisplayDays)
    VALUES (N'Bán Căn hộ 2PN Vinhomes Skylake Phạm Hùng view hồ điều hòa chính chủ',
            N'Căn hộ tầng trung tòa S2 ban công Đông Nam thoáng mát, đầy đủ nội thất cao cấp, sổ hồng chính chủ sẵn sàng giao dịch.',
            6850000000, 76, 2, 2, N'Đường Phạm Hùng, Phường Mỹ Đình 1', N'Hà Nội', N'Nam Từ Liêm', N'Đông Nam',
            'Sale', 'Approved', @U_NoPush, DATEADD(DAY, -4, GETUTCDATE()), GETUTCDATE(),
            'https://images.unsplash.com/photo-1545324418-cc1a3fa10c00?auto=format&fit=crop&w=1200&q=80',
            83, 0, 0, 1, DATEADD(DAY, -4, GETUTCDATE()), 30);

-- Bật sẵn 1 tin mẫu có AutoPushEnabled = 1 cho seller@batdongsan.vn để dễ kiểm tra cơ chế đẩy tin tự động
UPDATE TOP (1) Listings
SET AutoPushEnabled = 1, AutoPushTimes = '08:30,19:30', AutoPushPerDay = 2, AutoPushUseWallet = 1
WHERE OwnerId = @U_Seller AND Status = 'Approved' AND AutoPushEnabled = 0;

-- Bảo đảm bảng Leads có đủ cả 6 trạng thái (NEW, CONSULTING, VIEWING, NEGOTIATING, DEALT, CANCELED)
DECLARE @AnySaleId INT = (SELECT TOP 1 Id FROM Listings WHERE Status = 'Approved' AND Type = 'Sale' ORDER BY Id ASC);
DECLARE @AnySaleOwner INT = (SELECT TOP 1 OwnerId FROM Listings WHERE Id = @AnySaleId);
IF @AnySaleId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Leads WHERE Status = 'CANCELED')
    INSERT INTO Leads (ListingId, OwnerId, CustomerName, CustomerPhone, CustomerEmail, Notes, Status, ResponseMessage, RespondedAt, CreatedAt)
    VALUES (@AnySaleId, @AnySaleOwner, N'Ngô Bảo Châu', '0923456789', 'chau.ngo@hcmut.edu.vn', N'Tôi quan tâm căn này, có bớt thêm chi phí sang tên không?', 'CANCELED', N'Khách đã đổi kế hoạch chuyển sang khu vực khác.', DATEADD(DAY, -2, GETUTCDATE()), DATEADD(DAY, -3, GETUTCDATE()));

IF @AnySaleId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Leads WHERE Status = 'NEGOTIATING')
    INSERT INTO Leads (ListingId, OwnerId, CustomerName, CustomerPhone, CustomerEmail, Notes, Status, ResponseMessage, RespondedAt, CreatedAt)
    VALUES (@AnySaleId, @AnySaleOwner, N'Đức Anh', '0911456789', 'ducanh88@gmail.com', N'Gia đình đã xem thực tế rất ưng ý, muốn thương lượng giá chốt cọc trong tuần.', 'NEGOTIATING', N'Chủ nhà sẵn sàng gia lộc và hỗ trợ thủ tục công chứng sang tên.', DATEADD(HOUR, -5, GETUTCDATE()), DATEADD(DAY, -1, GETUTCDATE()));

PRINT N'>>> PHẦN 13: ĐÃ CHUẨN HÓA TOÀN BỘ CSDL, TẠO INDEX 1 CCCD = 1 TÀI KHOẢN & BỔ SUNG ĐỦ DỮ LIỆU!';
GO
