using Batdongsancode.Data;
using Batdongsancode.Models;
using Batdongsancode.Helpers;
using Microsoft.EntityFrameworkCore;

namespace Batdongsancode.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext context)
    {
        // 1. Seed Users nếu thiếu
        var defaultPasswordHash = BCrypt.Net.BCrypt.HashPassword("123456");

        var usersToSeed = new List<User>
        {
            new User { Email = "admin@batdongsan.vn", PasswordHash = defaultPasswordHash, FullName = "Quản trị viên Hệ thống", Role = Role.Admin, IsActive = true, CreatedAt = DateTime.UtcNow },
            new User { Email = "seller@batdongsan.vn", PasswordHash = defaultPasswordHash, FullName = "Nguyễn Văn Bán (Chính chủ)", Role = Role.Seller, IsActive = true, CreatedAt = DateTime.UtcNow },
            new User { Email = "landlord@batdongsan.vn", PasswordHash = defaultPasswordHash, FullName = "Trần Thị Cho Thuê", Role = Role.Landlord, IsActive = true, CreatedAt = DateTime.UtcNow },
            new User { Email = "agent@batdongsan.vn", PasswordHash = defaultPasswordHash, FullName = "Lê Hoàng Môi Giới (Chuyên BĐS)", Role = Role.Agent, IsActive = true, CreatedAt = DateTime.UtcNow },
            new User { Email = "buyer@batdongsan.vn", PasswordHash = defaultPasswordHash, FullName = "Phạm Khách Mua", Role = Role.Buyer, IsActive = true, CreatedAt = DateTime.UtcNow },
            new User { Email = "tenant@batdongsan.vn", PasswordHash = defaultPasswordHash, FullName = "Vũ Khách Thuê Nhà", Role = Role.Tenant, IsActive = true, CreatedAt = DateTime.UtcNow }
        };

        foreach (var u in usersToSeed)
        {
            var existing = await context.Users.FirstOrDefaultAsync(x => x.Email == u.Email);
            if (existing == null)
            {
                context.Users.Add(u);
            }
        }
        await context.SaveChangesAsync();

        // 2. Seed Tin đăng mẫu nếu chưa có
        if (!await context.Listings.AnyAsync())
        {
            var seller = await context.Users.FirstOrDefaultAsync(u => u.Role == Role.Seller) 
                         ?? await context.Users.FirstAsync();
            var landlord = await context.Users.FirstOrDefaultAsync(u => u.Role == Role.Landlord) 
                           ?? seller;
            var agent = await context.Users.FirstOrDefaultAsync(u => u.Role == Role.Agent) 
                        ?? seller;

            var sampleListings = new List<Listing>
            {
                new Listing
                {
                    Title = "Bán Biệt thự Đơn lập Vinhomes Riverside Long Biên",
                    Description = "Biệt thự view hồ điều hòa, hoàn thiện full nội thất Ý cao cấp, sân vườn rộng thoáng, an ninh 24/7. Sổ đỏ chính chủ.",
                    Type = PropertyType.Sale,
                    Price = 38500000000m,
                    Address = "Đường Hoa Lan, KĐT Vinhomes Riverside",
                    City = "Hà Nội",
                    District = "Long Biên",
                    Direction = "Đông Nam",
                    Area = 320,
                    Bedrooms = 5,
                    Bathrooms = 5,
                    ImageUrls = "https://images.unsplash.com/photo-1600596542815-ffad4c1539a9?auto=format&fit=crop&w=1200&q=80",
                    Status = ListingStatus.Approved,
                    IsVip = true,
                    IsVerified = true,
                    ViewCount = 128,
                    OwnerId = seller.Id,
                    CreatedAt = DateTime.UtcNow.AddDays(-2),
                    UpdatedAt = DateTime.UtcNow
                },
                new Listing
                {
                    Title = "Căn hộ cao cấp 2PN The Landmark 81 view toàn cảnh",
                    Description = "Căn hộ tầng cao, ban công thoáng mát ngắm sông và trung tâm thành phố. Đầy đủ tiện ích hồ bơi vô cực, TTTM Vincom.",
                    Type = PropertyType.Rent,
                    Price = 28000000m,
                    Address = "720A Điện Biên Phủ, Phường 22",
                    City = "TP. Hồ Chí Minh",
                    District = "Bình Thạnh",
                    Direction = "Nam",
                    Area = 78.5,
                    Bedrooms = 2,
                    Bathrooms = 2,
                    ImageUrls = "https://images.unsplash.com/photo-1545324418-cc1a3fa10c00?auto=format&fit=crop&w=1200&q=80",
                    Status = ListingStatus.Approved,
                    IsVip = false,
                    IsVerified = true,
                    ViewCount = 95,
                    OwnerId = landlord.Id,
                    CreatedAt = DateTime.UtcNow.AddDays(-1),
                    UpdatedAt = DateTime.UtcNow
                },
                new Listing
                {
                    Title = "Nhà phố thương mại Shophouse mặt tiền Quận 1 kinh doanh đắc địa",
                    Description = "Nhà 1 trệt 3 lầu sân thượng, vị trí đắc địa kinh doanh nhà hàng, spa hoặc cho thuê văn phòng lợi nhuận cao.",
                    Type = PropertyType.Sale,
                    Price = 18500000000m,
                    Address = "88 Hai Bà Trưng, Phường Bến Nghé",
                    City = "TP. Hồ Chí Minh",
                    District = "Quận 1",
                    Direction = "Đông",
                    Area = 110,
                    Bedrooms = 4,
                    Bathrooms = 4,
                    ImageUrls = "https://images.unsplash.com/photo-1512917774080-9991f1c4c750?auto=format&fit=crop&w=1200&q=80",
                    Status = ListingStatus.Approved,
                    IsVip = true,
                    IsVerified = true,
                    ViewCount = 210,
                    OwnerId = agent.Id,
                    CreatedAt = DateTime.UtcNow.AddHours(-12),
                    UpdatedAt = DateTime.UtcNow
                },
                new Listing
                {
                    Title = "Cho thuê căn hộ dịch vụ Studio đầy đủ tiện nghi Quận 3",
                    Description = "Căn hộ mini mới tinh, giờ giấc tự do, có bảo vệ, thang máy, wifi tốc độ cao, máy giặt riêng.",
                    Type = PropertyType.Rent,
                    Price = 8500000m,
                    Address = "150 Lê Văn Sỹ, Phường 10",
                    City = "TP. Hồ Chí Minh",
                    District = "Quận 3",
                    Direction = "Tây",
                    Area = 35,
                    Bedrooms = 1,
                    Bathrooms = 1,
                    ImageUrls = "https://images.unsplash.com/photo-1522708323590-d24dbb6b0267?auto=format&fit=crop&w=1200&q=80",
                    Status = ListingStatus.Pending, // Tin đang chờ admin kiểm duyệt
                    IsVip = false,
                    IsVerified = false,
                    ViewCount = 0,
                    OwnerId = landlord.Id,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                }
            };

            context.Listings.AddRange(sampleListings);
            await context.SaveChangesAsync();
        }

        // 3. Backfill PropertyFingerprint và tạo 2 cặp tin test trùng lặp thực thể BĐS
        await BackfillFingerprintsAndDuplicateTestPairsAsync(context);

        // 4. Bổ sung tin đăng mẫu có cài đặt thời gian hẹn giờ đăng (chờ Admin duyệt & đã duyệt chờ giờ)
        await EnsureSampleScheduledListingsAsync(context);
    }

    public static async Task EnsureSampleScheduledListingsAsync(AppDbContext context)
    {
        var nowUtc = DateTime.UtcNow;
        // Chỉ seed 1 lần duy nhất nếu chưa từng có các tin đăng hẹn giờ mẫu
        if (await context.Listings.AnyAsync(l => (l.ScheduledAt != null && l.ScheduledAt > nowUtc)
            || l.Title.Contains("(Hẹn giờ đăng)")
            || l.Title.Contains("(Đã duyệt hẹn giờ)")))
            return;

        var allActiveUsers = await context.Users.Where(u => u.IsActive).ToListAsync();
        var seller = allActiveUsers.FirstOrDefault(u => u.Role.HasFlag(Role.Seller))
                     ?? allActiveUsers.FirstOrDefault(u => !u.Role.HasFlag(Role.Admin));
        var landlord = allActiveUsers.FirstOrDefault(u => u.Role.HasFlag(Role.Landlord)) ?? seller;
        var agent = allActiveUsers.FirstOrDefault(u => u.Role.HasFlag(Role.Agent)) ?? seller;
        if (seller == null) return;

        var sched1 = nowUtc.AddHours(2);
        var sched2 = nowUtc.AddHours(5);
        var sched3 = nowUtc.AddDays(1);
        var sched4 = nowUtc.AddHours(3);

        var scheduledSamples = new List<Listing>
        {
            new Listing
            {
                Title = "Bán Penthouse Duplex The River Thủ Thiêm view sông trực diện (Hẹn giờ đăng)",
                Description = "Căn hộ Penthouse 2 tầng bàn giao hoàn thiện nội thất châu Âu, sân vườn riêng ngắm trọn sông Sài Gòn và trung tâm Quận 1. Đã có sổ hồng chính chủ.",
                Type = PropertyType.Sale,
                Price = 42000000000m,
                Address = "Đại lộ Vòng Cung, Khu đô thị Thủ Thiêm",
                City = "TP. Hồ Chí Minh",
                District = "TP. Thủ Đức",
                Direction = "Đông Nam",
                Area = 265,
                Bedrooms = 4,
                Bathrooms = 4,
                ImageUrls = "https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600596542815-ffad4c1539a9?auto=format&fit=crop&w=1200&q=80",
                Status = ListingStatus.Pending,
                IsVip = false,
                VipTier = 0,
                IsVerified = false,
                ViewCount = 0,
                OwnerId = seller.Id,
                ScheduledAt = sched1,
                DisplayDays = 30,
                ExpiresAt = sched1.AddDays(30),
                PriorityTime = sched1,
                CreatedAt = nowUtc,
                UpdatedAt = nowUtc
            },
            new Listing
            {
                Title = "Bán Biệt thự đơn lập khu compound Thảo Điền có hồ bơi riêng (Hẹn giờ đăng)",
                Description = "Biệt thự 3 tầng thiết kế hiện đại, sân vườn cây xanh thoáng mát, an ninh khép kín 24/7, gần trường quốc tế BIS. Thương lượng trực tiếp với chủ nhà.",
                Type = PropertyType.Sale,
                Price = 58000000000m,
                Address = "189 Nguyễn Văn Hưởng, Phường Thảo Điền",
                City = "TP. Hồ Chí Minh",
                District = "TP. Thủ Đức",
                Direction = "Nam",
                Area = 350,
                Bedrooms = 5,
                Bathrooms = 6,
                ImageUrls = "https://images.unsplash.com/photo-1613490493576-7fde63acd811?auto=format&fit=crop&w=1200&q=80",
                Status = ListingStatus.Pending,
                IsVip = false,
                VipTier = 0,
                IsVerified = false,
                ViewCount = 0,
                OwnerId = (agent ?? seller).Id,
                ScheduledAt = sched2,
                DisplayDays = 15,
                ExpiresAt = sched2.AddDays(15),
                PriorityTime = sched2,
                CreatedAt = nowUtc,
                UpdatedAt = nowUtc
            },
            new Listing
            {
                Title = "Cho thuê mặt bằng góc 2 mặt tiền Nguyễn Trãi kinh doanh sầm uất (Hẹn giờ đăng)",
                Description = "Mặt bằng tầng 1 thông sàn diện tích rộng, vỉa hè 6m để xe thoải mái, phù hợp showroom, ngân hàng, nhà hàng cao cấp hoặc chuỗi cafe thương hiệu.",
                Type = PropertyType.Rent,
                Price = 65000000m,
                Address = "312 Nguyễn Trãi, Phường Thượng Đình",
                City = "Hà Nội",
                District = "Thanh Xuân",
                Direction = "Đông Bắc",
                Area = 140,
                Bedrooms = 0,
                Bathrooms = 2,
                ImageUrls = "https://images.unsplash.com/photo-1497366216548-37526070297c?auto=format&fit=crop&w=1200&q=80",
                Status = ListingStatus.Pending,
                IsVip = false,
                VipTier = 0,
                IsVerified = false,
                ViewCount = 0,
                OwnerId = (landlord ?? seller).Id,
                ScheduledAt = sched3,
                DisplayDays = 0, // Vĩnh viễn
                ExpiresAt = null,
                CreatedAt = nowUtc,
                UpdatedAt = nowUtc
            },
            new Listing
            {
                Title = "Bán Căn hộ 3PN Masteri West Heights Smart City full nội thất cao cấp (Đã duyệt hẹn giờ)",
                Description = "Căn góc 3 phòng ngủ view công viên trung tâm, đã kiểm duyệt trước và hẹn giờ vàng tự động công khai lên hệ thống sàn.",
                Type = PropertyType.Sale,
                Price = 5400000000m,
                Address = "KĐT Vinhomes Smart City, Phường Tây Mỗ",
                City = "Hà Nội",
                District = "Nam Từ Liêm",
                Direction = "Đông Nam",
                Area = 89,
                Bedrooms = 3,
                Bathrooms = 2,
                ImageUrls = "https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?auto=format&fit=crop&w=1200&q=80",
                Status = ListingStatus.Approved,
                IsVip = false,
                VipTier = 0,
                IsVerified = true,
                ViewCount = 0,
                OwnerId = (agent ?? seller).Id,
                ScheduledAt = sched4,
                DisplayDays = 60,
                ExpiresAt = sched4.AddDays(60),
                PriorityTime = sched4,
                CreatedAt = nowUtc,
                UpdatedAt = nowUtc
            }
        };

        foreach (var item in scheduledSamples)
        {
            item.PropertyFingerprint = PropertyFingerprintHelper.GenerateFingerprint(
                item.Type.ToString(), item.City, item.District, item.Address, item.Area, item.Bedrooms);
        }

        context.Listings.AddRange(scheduledSamples);
        await context.SaveChangesAsync();
    }

    public static async Task BackfillFingerprintsAndDuplicateTestPairsAsync(AppDbContext context)
    {
        // A. Backfill toàn bộ tin cũ đang có PropertyFingerprint == null
        var allListings = await context.Listings.ToListAsync();
        bool hasChanges = false;

        foreach (var l in allListings)
        {
            var calculatedFingerprint = PropertyFingerprintHelper.GenerateFingerprint(
                l.Type.ToString(),
                l.City,
                l.District,
                l.Address,
                l.Area,
                l.Bedrooms);

            if (string.IsNullOrWhiteSpace(l.PropertyFingerprint) || l.PropertyFingerprint != calculatedFingerprint)
            {
                l.PropertyFingerprint = calculatedFingerprint;
                hasChanges = true;
            }
        }

        if (hasChanges)
        {
            await context.SaveChangesAsync();
        }

        // B. Seed 2 cặp tin mẫu trùng lặp thực thể BĐS để test UI
        var seller = await context.Users.FirstOrDefaultAsync(u => u.Email == "seller@batdongsan.vn") 
                     ?? await context.Users.FirstOrDefaultAsync(u => u.Role == Role.Seller);
        var landlord = await context.Users.FirstOrDefaultAsync(u => u.Email == "landlord@batdongsan.vn") 
                       ?? await context.Users.FirstOrDefaultAsync(u => u.Role == Role.Landlord);
        var agent = await context.Users.FirstOrDefaultAsync(u => u.Email == "agent@batdongsan.vn") 
                    ?? await context.Users.FirstOrDefaultAsync(u => u.Role == Role.Agent);

        if (seller != null && agent != null)
        {
            // Cặp 1: Bán Căn hộ 2PN Landmark 81 (Seller: 6.75 tỷ, Agent: 6.8 tỷ)
            var landmarkFingerprint = PropertyFingerprintHelper.GenerateFingerprint(
                "Sale",
                "Hồ Chí Minh",
                "Bình Thạnh",
                "208 Nguyễn Hữu Cảnh, Phường 22",
                78.5,
                2);

            var existingSellerLandmark = await context.Listings.FirstOrDefaultAsync(l => 
                l.OwnerId == seller.Id && l.PropertyFingerprint == landmarkFingerprint);

            if (existingSellerLandmark == null)
            {
                var sellerLandmark = new Listing
                {
                    Title = "Chính chủ cần bán gấp Căn hộ 2PN Landmark 81 Vinhomes Central Park",
                    Description = "Gia đình cần tiền kinh doanh bán gấp căn 2PN Landmark 81, tầng 32 view công viên và sông Sài Gòn. Sổ hồng trao tay, tặng toàn bộ nội thất cao cấp.",
                    Type = PropertyType.Sale,
                    Price = 6750000000m, // 6.75 tỷ
                    Address = "208 Nguyễn Hữu Cảnh, Phường 22",
                    City = "Hồ Chí Minh",
                    District = "Bình Thạnh",
                    Direction = "Đông Nam",
                    Area = 78.5,
                    Bedrooms = 2,
                    Bathrooms = 2,
                    ImageUrls = "https://images.unsplash.com/photo-1545324418-cc1a3fa10c00?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1512917774080-9991f1c4c750?auto=format&fit=crop&w=1200&q=80",
                    Status = ListingStatus.Approved,
                    IsVip = false,
                    IsVerified = true,
                    ViewCount = 145,
                    OwnerId = seller.Id,
                    PropertyFingerprint = landmarkFingerprint,
                    CreatedAt = DateTime.UtcNow.AddDays(-3),
                    UpdatedAt = DateTime.UtcNow
                };
                context.Listings.Add(sellerLandmark);
                await context.SaveChangesAsync();
            }

            var existingAgentLandmark = await context.Listings.FirstOrDefaultAsync(l => 
                l.OwnerId == agent.Id && l.PropertyFingerprint == landmarkFingerprint);

            if (existingAgentLandmark == null)
            {
                var agentLandmark = new Listing
                {
                    Title = "Bán Căn hộ 2PN Landmark 81 Vinhomes Central Park view sông",
                    Description = "Căn hộ cao cấp 2 phòng ngủ tòa The Landmark 81, diện tích 78.5m2, nội thất tiêu chuẩn 5 sao sang trọng. Hỗ trợ vay ngân hàng 70%.",
                    Type = PropertyType.Sale,
                    Price = 6800000000m, // 6.8 tỷ
                    Address = "208 Nguyễn Hữu Cảnh, Phường 22",
                    City = "Hồ Chí Minh",
                    District = "Bình Thạnh",
                    Direction = "Đông Nam",
                    Area = 78.5,
                    Bedrooms = 2,
                    Bathrooms = 2,
                    ImageUrls = "https://images.unsplash.com/photo-1545324418-cc1a3fa10c00?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600596542815-ffad4c1539a9?auto=format&fit=crop&w=1200&q=80",
                    Status = ListingStatus.Approved,
                    IsVip = true,
                    IsVerified = true,
                    ViewCount = 380,
                    OwnerId = agent.Id,
                    PropertyFingerprint = landmarkFingerprint,
                    PriorityTime = DateTime.UtcNow.AddHours(2),
                    CreatedAt = DateTime.UtcNow.AddDays(-2),
                    UpdatedAt = DateTime.UtcNow
                };
                context.Listings.Add(agentLandmark);
                await context.SaveChangesAsync();
            }
        }

        if (landlord != null && agent != null)
        {
            // Cặp 2: Cho thuê Duplex DCapitale Trần Duy Hưng (Landlord: 28 triệu, Agent: 29.5 triệu)
            var dcapitaleFingerprint = PropertyFingerprintHelper.GenerateFingerprint(
                "Rent",
                "Hà Nội",
                "Cầu Giấy",
                "119 Trần Duy Hưng, Trung Hòa",
                120,
                3);

            var existingLandlordDcap = await context.Listings.FirstOrDefaultAsync(l => 
                l.OwnerId == landlord.Id && l.PropertyFingerprint == dcapitaleFingerprint);

            if (existingLandlordDcap == null)
            {
                var landlordDcap = new Listing
                {
                    Title = "Cho thuê Căn hộ Duplex DCapitale Trần Duy Hưng full nội thất Ý",
                    Description = "Chính chủ cho thuê căn hộ thông tầng Duplex DCapitale Trần Duy Hưng, diện tích 120m2, 3PN 3WC, full đồ xịn nhập khẩu từ Ý, ban công view hồ điều hòa.",
                    Type = PropertyType.Rent,
                    Price = 28000000m, // 28 triệu
                    Address = "119 Trần Duy Hưng, Trung Hòa",
                    City = "Hà Nội",
                    District = "Cầu Giấy",
                    Direction = "Đông Nam",
                    Area = 120,
                    Bedrooms = 3,
                    Bathrooms = 3,
                    ImageUrls = "https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1512917774080-9991f1c4c750?auto=format&fit=crop&w=1200&q=80",
                    Status = ListingStatus.Approved,
                    IsVip = false,
                    IsVerified = true,
                    ViewCount = 210,
                    OwnerId = landlord.Id,
                    PropertyFingerprint = dcapitaleFingerprint,
                    CreatedAt = DateTime.UtcNow.AddDays(-4),
                    UpdatedAt = DateTime.UtcNow
                };
                context.Listings.Add(landlordDcap);
                await context.SaveChangesAsync();
            }

            var existingAgentDcap = await context.Listings.FirstOrDefaultAsync(l => 
                l.OwnerId == agent.Id && l.PropertyFingerprint == dcapitaleFingerprint);

            if (existingAgentDcap == null)
            {
                var agentDcap = new Listing
                {
                    Title = "Môi giới độc quyền Cho thuê Căn hộ Duplex DCapitale Trần Duy Hưng",
                    Description = "Văn phòng BĐS đại diện độc quyền cho thuê căn hộ Duplex sang trọng tại DCapitale Trần Duy Hưng, 120m2, 3 phòng ngủ master, tiện ích 5 sao đầy đủ.",
                    Type = PropertyType.Rent,
                    Price = 29500000m, // 29.5 triệu
                    Address = "119 Trần Duy Hưng, Trung Hòa",
                    City = "Hà Nội",
                    District = "Cầu Giấy",
                    Direction = "Đông Nam",
                    Area = 120,
                    Bedrooms = 3,
                    Bathrooms = 3,
                    ImageUrls = "https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?auto=format&fit=crop&w=1200&q=80,https://images.unsplash.com/photo-1600596542815-ffad4c1539a9?auto=format&fit=crop&w=1200&q=80",
                    Status = ListingStatus.Approved,
                    IsVip = true,
                    IsVerified = true,
                    ViewCount = 420,
                    OwnerId = agent.Id,
                    PropertyFingerprint = dcapitaleFingerprint,
                    PriorityTime = DateTime.UtcNow.AddHours(3),
                    CreatedAt = DateTime.UtcNow.AddDays(-1),
                    UpdatedAt = DateTime.UtcNow
                };
                context.Listings.Add(agentDcap);
                await context.SaveChangesAsync();
            }
        }

        // 3. Seed Lịch sử giao dịch mua gói dịch vụ (PackageTransactions) nếu chưa có
        if (!await context.PackageTransactions.AnyAsync())
        {
            var txnSeller = await context.Users.FirstOrDefaultAsync(u => u.Email == "seller@batdongsan.vn");
            var txnLandlord = await context.Users.FirstOrDefaultAsync(u => u.Email == "landlord@batdongsan.vn");
            var txnAgent = await context.Users.FirstOrDefaultAsync(u => u.Email == "agent@batdongsan.vn");
            var owner10 = await context.Users.FirstOrDefaultAsync(u => u.Email == "owner10@batdongsan.vn");
            var weekend = await context.Users.FirstOrDefaultAsync(u => u.Email == "weekend@batdongsan.vn");
            var quick3 = await context.Users.FirstOrDefaultAsync(u => u.Email == "quick3@batdongsan.vn");
            var single = await context.Users.FirstOrDefaultAsync(u => u.Email == "single@batdongsan.vn");

            var txns = new List<PackageTransaction>
            {
                new PackageTransaction { TransactionCode = "PAY-2099", UserId = txnSeller?.Id, UserName = txnSeller?.FullName ?? "Nguyễn Văn Bán (Chính chủ)", UserEmail = "seller@batdongsan.vn", UserPhone = txnSeller?.Phone ?? "0912345678", PackageId = "push_owner_10", PackageName = "Gói Chính chủ 10 lượt (Vĩnh viễn)", AddedPushes = 10, Amount = 99000, PaymentMethod = "VNPAY QR", CreatedAt = DateTime.UtcNow.AddMinutes(-35), IsRetail = true, Status = "Thành công" },
                new PackageTransaction { TransactionCode = "PAY-2098", UserId = owner10?.Id, UserName = owner10?.FullName ?? "Vũ Đình Cường (Chủ biệt thự)", UserEmail = owner10?.Email ?? "owner10@batdongsan.vn", UserPhone = owner10?.Phone ?? "0977888999", PackageId = "push_owner_10", PackageName = "Gói Chính chủ 10 lượt (Vĩnh viễn)", AddedPushes = 10, Amount = 99000, PaymentMethod = "Ví MoMo", CreatedAt = DateTime.UtcNow.AddHours(-2), IsRetail = true, Status = "Thành công" },
                new PackageTransaction { TransactionCode = "PAY-2088", UserId = txnAgent?.Id, UserName = txnAgent?.FullName ?? "Lê Hoàng Môi Giới BĐS", UserEmail = "agent@batdongsan.vn", UserPhone = txnAgent?.Phone ?? "0909999888", PackageId = "premium", PackageName = "Hội viên Cao cấp", AddedPushes = 50, Amount = 2200000, PaymentMethod = "VNPAY QR", CreatedAt = DateTime.UtcNow.AddHours(-5), IsRetail = false, Status = "Thành công" },
                new PackageTransaction { TransactionCode = "PAY-2075", UserId = null, UserName = "Trần Thanh Phong (Sàn CenLand)", UserEmail = "phong.tran@cenland.vn", UserPhone = "0905112233", PackageId = "standard", PackageName = "Hội viên Tiêu chuẩn", AddedPushes = 30, Amount = 1267000, PaymentMethod = "Chuyển khoản VietQR", CreatedAt = DateTime.UtcNow.AddHours(-11), IsRetail = false, Status = "Thành công" },
                new PackageTransaction { TransactionCode = "PAY-2065", UserId = txnSeller?.Id, UserName = txnSeller?.FullName ?? "Nguyễn Văn Bán (Chính chủ)", UserEmail = "seller@batdongsan.vn", UserPhone = txnSeller?.Phone ?? "0912345678", PackageId = "standard", PackageName = "Hội viên Tiêu chuẩn", AddedPushes = 30, Amount = 1267000, PaymentMethod = "Ví MoMo", CreatedAt = DateTime.UtcNow.AddHours(-18), IsRetail = false, Status = "Thành công" },
                new PackageTransaction { TransactionCode = "PAY-2055", UserId = null, UserName = "Hoàng Thị Kim Liên", UserEmail = "lien.kimhoang@gmail.com", UserPhone = "0938112244", PackageId = "push_weekend", PackageName = "Gói Cuối tuần vàng (4 lượt)", AddedPushes = 4, Amount = 49000, PaymentMethod = "VNPAY QR", CreatedAt = DateTime.UtcNow.AddHours(-23), IsRetail = true, Status = "Thành công" },
                new PackageTransaction { TransactionCode = "PAY-2049", UserId = weekend?.Id, UserName = weekend?.FullName ?? "Phan Văn Nam (Chủ nhà)", UserEmail = weekend?.Email ?? "weekend@batdongsan.vn", UserPhone = weekend?.Phone ?? "0966555444", PackageId = "push_weekend", PackageName = "Gói Cuối tuần vàng (4 lượt)", AddedPushes = 4, Amount = 49000, PaymentMethod = "Ví MoMo", CreatedAt = DateTime.UtcNow.AddDays(-1).AddHours(-4), IsRetail = true, Status = "Thành công" },
                new PackageTransaction { TransactionCode = "PAY-2042", UserId = txnLandlord?.Id, UserName = txnLandlord?.FullName ?? "Trần Thị Cho Thuê", UserEmail = "landlord@batdongsan.vn", UserPhone = txnLandlord?.Phone ?? "0987654321", PackageId = "basic", PackageName = "Hội viên Cơ bản", AddedPushes = 15, Amount = 467000, PaymentMethod = "Chuyển khoản VietQR", CreatedAt = DateTime.UtcNow.AddDays(-1).AddHours(-9), IsRetail = false, Status = "Thành công" },
                new PackageTransaction { TransactionCode = "PAY-2039", UserId = quick3?.Id, UserName = quick3?.FullName ?? "Hoàng Thị Mai (Chủ căn hộ)", UserEmail = quick3?.Email ?? "quick3@batdongsan.vn", UserPhone = quick3?.Phone ?? "0944333222", PackageId = "push_quick_3", PackageName = "Combo Bán nhanh 3 lượt", AddedPushes = 3, Amount = 39000, PaymentMethod = "VNPAY QR", CreatedAt = DateTime.UtcNow.AddDays(-2), IsRetail = true, Status = "Thành công" },
                new PackageTransaction { TransactionCode = "PAY-2038", UserId = txnAgent?.Id, UserName = txnAgent?.FullName ?? "Lê Hoàng Môi Giới BĐS", UserEmail = "agent@batdongsan.vn", UserPhone = txnAgent?.Phone ?? "0909999888", PackageId = "push_quick_3", PackageName = "Combo Bán nhanh 3 lượt", AddedPushes = 3, Amount = 39000, PaymentMethod = "Chuyển khoản VietQR", CreatedAt = DateTime.UtcNow.AddDays(-2).AddHours(-7), IsRetail = true, Status = "Thành công" },
                new PackageTransaction { TransactionCode = "PAY-2035", UserId = null, UserName = "Ngô Bảo Long (Môi giới Thủ Đức)", UserEmail = "long.ngo@thuduc-land.com", UserPhone = "0919887766", PackageId = "standard", PackageName = "Hội viên Tiêu chuẩn", AddedPushes = 30, Amount = 1267000, PaymentMethod = "VNPAY QR", CreatedAt = DateTime.UtcNow.AddDays(-3), IsRetail = false, Status = "Thành công" },
                new PackageTransaction { TransactionCode = "PAY-2025", UserId = null, UserName = "Đinh Gia Huy (Chủ liền kề)", UserEmail = "huy.dinhgia@gmail.com", UserPhone = "0977112200", PackageId = "push_owner_10", PackageName = "Gói Chính chủ 10 lượt (Vĩnh viễn)", AddedPushes = 10, Amount = 99000, PaymentMethod = "Ví MoMo", CreatedAt = DateTime.UtcNow.AddDays(-3).AddHours(-10), IsRetail = true, Status = "Thành công" },
                new PackageTransaction { TransactionCode = "PAY-2020", UserId = null, UserName = "Nguyễn Minh Châu", UserEmail = "chau.nguyen@vinhomes.vn", UserPhone = "0908334455", PackageId = "premium", PackageName = "Hội viên Cao cấp", AddedPushes = 50, Amount = 2200000, PaymentMethod = "Chuyển khoản VietQR", CreatedAt = DateTime.UtcNow.AddDays(-4), IsRetail = false, Status = "Thành công" },
                new PackageTransaction { TransactionCode = "PAY-2015", UserId = single?.Id, UserName = single?.FullName ?? "Đỗ Đức Toàn (Chính chủ)", UserEmail = single?.Email ?? "single@batdongsan.vn", UserPhone = single?.Phone ?? "0933222111", PackageId = "push_single", PackageName = "Đẩy tin lẻ 1 lượt", AddedPushes = 1, Amount = 15000, PaymentMethod = "Chuyển khoản VietQR", CreatedAt = DateTime.UtcNow.AddDays(-4).AddHours(-5), IsRetail = true, Status = "Thành công" },
                new PackageTransaction { TransactionCode = "PAY-2010", UserId = null, UserName = "Bùi Thu Trang", UserEmail = "trang.buithu@gmail.com", UserPhone = "0988776655", PackageId = "push_single", PackageName = "Đẩy tin lẻ 1 lượt", AddedPushes = 1, Amount = 15000, PaymentMethod = "Ví MoMo", CreatedAt = DateTime.UtcNow.AddDays(-5), IsRetail = true, Status = "Thành công" },
                new PackageTransaction { TransactionCode = "PAY-2005", UserId = null, UserName = "Võ Thành Đạt", UserEmail = "dat.vothanh@gmail.com", UserPhone = "0911223344", PackageId = "basic", PackageName = "Hội viên Cơ bản", AddedPushes = 15, Amount = 467000, PaymentMethod = "VNPAY QR", CreatedAt = DateTime.UtcNow.AddDays(-6), IsRetail = false, Status = "Thành công" }
            };

            context.PackageTransactions.AddRange(txns);
            await context.SaveChangesAsync();
        }
    }
}
