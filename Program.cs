using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IO.Compression;
using System.Text;
using Batdongsancode.Data;
using Batdongsancode.Helpers;
using Batdongsancode.Services.Interfaces;
using Batdongsancode.Services.Implementations;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
    options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(new[]
    {
        "text/html",
        "application/json",
        "text/css",
        "application/javascript"
    });
});
builder.Services.Configure<BrotliCompressionProviderOptions>(opt => opt.Level = CompressionLevel.Fastest);
builder.Services.Configure<GzipCompressionProviderOptions>(opt => opt.Level = CompressionLevel.Fastest);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Configuration
var configuration = builder.Configuration;

// Tự động nhận diện SQL Server Instance khả dụng trên máy (SQL Server chuẩn '.', 'localhost', 'SQLEXPRESS' hoặc 'LocalDB')
string connectionString = ResolveSqlConnectionString(configuration);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

// JWT Authentication
var jwtSettings = configuration.GetSection("JwtSettings");
var secretKey = jwtSettings["SecretKey"] ?? "BatDongSanSuperSecretKey2026!@#$%^&*()VeryLongKey";
var issuer = jwtSettings["Issuer"] ?? "BatDongSanAPI";
var audience = jwtSettings["Audience"] ?? "BatDongSanClients";
var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = issuer,
        ValidAudience = audience,
        IssuerSigningKey = key,
        ClockSkew = TimeSpan.Zero
    };
});

// Authorization policies based on Role claim
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("RequireBuyer", policy => policy.RequireClaim("role", "Buyer"));
    options.AddPolicy("RequireSeller", policy => policy.RequireClaim("role", "Seller"));
    options.AddPolicy("RequireBroker", policy => policy.RequireClaim("role", "Broker"));
    options.AddPolicy("RequireAgency", policy => policy.RequireClaim("role", "Agency"));
    options.AddPolicy("RequireAdmin", policy => policy.RequireClaim("role", "Admin"));
});

// Register services
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IListingService, ListingService>();

var app = builder.Build();

// Tự động khởi tạo Database và nạp dữ liệu mẫu
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    try
    {
        // Tự động tạo Database và các bảng (Users, Listings, Leads, Reports...) nếu chưa tồn tại
        await db.Database.EnsureCreatedAsync();

        // Tự động kiểm tra và thêm các cột mới nếu Database đã tồn tại từ trước (Tránh lỗi Invalid column name 'AvatarUrl', v.v.)
        await EnsureDatabaseSchemaUpdatedAsync(db);

        await DbSeeder.SeedAsync(db);
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine(">>> [DATABASE OK] Đã kết nối cơ sở dữ liệu và nạp dữ liệu mẫu thành công!");
        Console.ResetColor();
    }
    catch (Exception ex)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine("==================================================================");
        Console.WriteLine(">>> [LỖI KẾT NỐI DATABASE]");
        Console.WriteLine($">>> Chi tiết lỗi: {ex.Message}");
        Console.WriteLine(">>> HƯỚNG DẪN KHẮC PHỤC TRÊN MÁY BẠN:");
        Console.WriteLine("    1. Mở file 'appsettings.json' kiểm tra dòng 'DefaultConnection'.");
        Console.WriteLine("    2. Kiểm tra tên SQL Server trong SSMS (thường là '.' hoặc 'localhost' hoặc 'localhost\\SQLEXPRESS').");
        Console.WriteLine("    3. Đảm bảo dịch vụ SQL Server (MSSQLSERVER hoặc SQLEXPRESS) trong Services.msc đang Chạy (Running).");
        Console.WriteLine("==================================================================");
        Console.ResetColor();
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// CORS - allow frontend to call API (phải đặt trước Auth)
app.UseCors(policy => policy
    .AllowAnyOrigin()
    .AllowAnyMethod()
    .AllowAnyHeader());

// Tắt HttpsRedirection ở local dev để không làm rơi rớt header Authorization khi gọi fetch giữa http/https
// app.UseHttpsRedirection();

// Nén phản hồi HTTP (Brotli / Gzip) giúp tải HTML và JSON nhanh hơn ~75%
app.UseResponseCompression();

// Serve static files from wwwroot (frontend HTML)
app.UseDefaultFiles(); // serves index.html as default page
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        var path = ctx.Context.Request.Path.Value ?? "";
        if (path.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/images/", StringComparison.OrdinalIgnoreCase))
        {
            ctx.Context.Response.Headers["Cache-Control"] = "public,max-age=86400";
        }
        else if (path.EndsWith(".html", StringComparison.OrdinalIgnoreCase))
        {
            ctx.Context.Response.Headers["Cache-Control"] = "no-cache";
        }
    }
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// ====================================================================
// HÀM TỰ ĐỘNG PHÁT HIỆN SQL SERVER ĐANG CHẠY TRÊN MÁY TÍNH
// ====================================================================
static string ResolveSqlConnectionString(IConfiguration config)
{
    var configured = config.GetConnectionString("DefaultConnection") ?? "";
    var candidateServers = new List<string>();

    // 1. Lấy server chỉ định trong appsettings.json nếu có
    if (!string.IsNullOrWhiteSpace(configured))
    {
        var match = System.Text.RegularExpressions.Regex.Match(configured, @"Server=([^;]+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (match.Success) candidateServers.Add(match.Groups[1].Value.Trim());
    }

    // 2. Danh sách các instance SQL Server chuẩn & phổ biến
    candidateServers.AddRange(new[] { ".", "localhost", "localhost\\SQLEXPRESS", "(localdb)\\mssqllocaldb" });

    foreach (var server in candidateServers.Distinct(StringComparer.OrdinalIgnoreCase))
    {
        // Thử kết nối tới instance đang chạy với timeout 1.5 giây
        var testStr = $"Server={server};Database=master;Trusted_Connection=True;TrustServerCertificate=True;Connect Timeout=2;";
        try
        {
            using var conn = new Microsoft.Data.SqlClient.SqlConnection(testStr);
            conn.Open();
            var finalConn = $"Server={server};Database=batdongsan;Trusted_Connection=True;TrustServerCertificate=True;";
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine($">>> [SQL SERVER TỰ ĐỘNG NHẬN DIỆN] Đang kết nối tới SQL Server: '{server}'");
            Console.ResetColor();
            return finalConn;
        }
        catch
        {
            // Bỏ qua nếu server này không chạy trên máy, tiếp tục tìm server khác
        }
    }

    // Nếu không ping được instance nào thì dùng cấu hình mặc định
    return string.IsNullOrWhiteSpace(configured) 
        ? "Server=.;Database=batdongsan;Trusted_Connection=True;TrustServerCertificate=True;" 
        : configured;
}

// ====================================================================
// HÀM TỰ ĐỘNG BỔ SUNG CỘT CÒN THIẾU TRONG DATABASE NẾU ĐÃ TẠO TỪ TRƯỚC
// (Tự động chữa lành Database, ngăn triệt để lỗi Invalid column name)
// ====================================================================
static async Task EnsureDatabaseSchemaUpdatedAsync(AppDbContext db)
{
    var alterSql = @"
        -- 1. BẢNG USERS
        IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'AvatarUrl')
            ALTER TABLE Users ADD AvatarUrl NVARCHAR(1000) NULL;

        IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'RemainingPushes')
            ALTER TABLE Users ADD RemainingPushes INT NOT NULL DEFAULT 5;

        IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'CurrentPackage')
            ALTER TABLE Users ADD CurrentPackage NVARCHAR(100) NULL DEFAULT N'Thành viên thường';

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

        -- 2. BẢNG LISTINGS
        IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Listings') AND name = 'PriorityTime')
            ALTER TABLE Listings ADD PriorityTime DATETIME2 NULL;

        IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Listings') AND name = 'PropertyFingerprint')
            ALTER TABLE Listings ADD PropertyFingerprint NVARCHAR(200) NULL;

        IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Listings') AND name = 'RejectReason')
            ALTER TABLE Listings ADD RejectReason NVARCHAR(500) NULL;

        IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Listings') AND name = 'ViewCount')
            ALTER TABLE Listings ADD ViewCount INT NOT NULL DEFAULT 0;

        IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Listings') AND name = 'IsVip')
            ALTER TABLE Listings ADD IsVip BIT NOT NULL DEFAULT 0;

        IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Listings') AND name = 'IsVerified')
            ALTER TABLE Listings ADD IsVerified BIT NOT NULL DEFAULT 0;

        IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Listings') AND name = 'Direction')
            ALTER TABLE Listings ADD Direction NVARCHAR(50) NULL;

        -- 3. BẢNG PACKAGETRANSACTIONS (Lịch sử mua gói & Xuất hóa đơn)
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

        -- 3. BẢNG LEADS
        IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Leads') AND name = 'ViewingDate')
            ALTER TABLE Leads ADD ViewingDate DATETIME2 NULL;

        IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Leads') AND name = 'ResponseNotes')
            ALTER TABLE Leads ADD ResponseNotes NVARCHAR(MAX) NULL;

        IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Leads') AND name = 'RespondedAt')
            ALTER TABLE Leads ADD RespondedAt DATETIME2 NULL;
    ";

    try
    {
        await Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.ExecuteSqlRawAsync(db.Database, alterSql);
    }
    catch (Exception ex)
    {
        Console.WriteLine($">>> [SCHEMA SYNC INFO] {ex.Message}");
    }
}

