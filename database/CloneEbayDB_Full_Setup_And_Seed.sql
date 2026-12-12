/* ============================================================================
   CLONE EBAY DATABASE - FULL SCHEMA, ADMIN EXTENSIONS & SEED DATA
   Project: PRN222 - Nhom 3 (Admin Portal - ASP.NET Core Razor Pages .NET 8)
   
   HUONG DAN SU DUNG:
   - Mo file nay trong SQL Server Management Studio (SSMS) hoac chay bang sqlcmd:
     sqlcmd -S ".\SQLEXPRESS" -E -i "d:\PROJEC_PRN222\database\CloneEbayDB_Full_Setup_And_Seed.sql"
   - Mat khau mac dinh cua TAT CA tai khoan mau: 123456
   - Dinh dang password hash: ASP.NET Core Identity V3 (PasswordHasher<User>)
     Hash cua "123456": AQAAAAIAAYagAAAAEBgCVH82QyaCph+j9z0YcCxwrecbMwPa7Jk40up84lmMbd6YFvArlr/yvTZtdnBGcQ==
   - 3 Role Admin noi bo: SuperAdmin, Monitor, Support (tai khoan support1 & support2)
   ============================================================================ */

SET NOCOUNT ON;
GO

USE master;
GO

IF DB_ID(N'CloneEbayDB') IS NOT NULL
BEGIN
    ALTER DATABASE CloneEbayDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE CloneEbayDB;
END
GO

CREATE DATABASE CloneEbayDB;
GO

USE CloneEbayDB;
GO

/* ============================================================================
   PHAN 1: 17 BANG GOC TU FILE clone_ebay_sqlserver_schema.sql (GIU NGUYEN CAU TRUC)
   ============================================================================ */

CREATE TABLE [User] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [username] NVARCHAR(100),
    [email] NVARCHAR(100) UNIQUE,
    [password] NVARCHAR(255),
    [role] NVARCHAR(20),
    [avatarURL] NVARCHAR(MAX)
);

CREATE TABLE [Address] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [userId] INT FOREIGN KEY REFERENCES [User](id),
    [fullName] NVARCHAR(100),
    [phone] NVARCHAR(20),
    [street] NVARCHAR(100),
    [city] NVARCHAR(50),
    [state] NVARCHAR(50),
    [country] NVARCHAR(50),
    [isDefault] BIT
);

CREATE TABLE [Category] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [name] NVARCHAR(100)
);

CREATE TABLE [Product] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [title] NVARCHAR(255),
    [description] NVARCHAR(MAX),
    [price] DECIMAL(10,2),
    [images] NVARCHAR(MAX),
    [categoryId] INT FOREIGN KEY REFERENCES [Category](id),
    [sellerId] INT FOREIGN KEY REFERENCES [User](id),
    [isAuction] BIT,
    [auctionEndTime] DATETIME
);

CREATE TABLE [OrderTable] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [buyerId] INT FOREIGN KEY REFERENCES [User](id),
    [addressId] INT FOREIGN KEY REFERENCES [Address](id),
    [orderDate] DATETIME,
    [totalPrice] DECIMAL(10,2),
    [status] NVARCHAR(20)
);

CREATE TABLE [OrderItem] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [orderId] INT FOREIGN KEY REFERENCES [OrderTable](id),
    [productId] INT FOREIGN KEY REFERENCES [Product](id),
    [quantity] INT,
    [unitPrice] DECIMAL(10,2)
);

CREATE TABLE [Payment] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [orderId] INT FOREIGN KEY REFERENCES [OrderTable](id),
    [userId] INT FOREIGN KEY REFERENCES [User](id),
    [amount] DECIMAL(10,2),
    [method] NVARCHAR(50),
    [status] NVARCHAR(20),
    [paidAt] DATETIME
);

CREATE TABLE [ShippingInfo] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [orderId] INT FOREIGN KEY REFERENCES [OrderTable](id),
    [carrier] NVARCHAR(100),
    [trackingNumber] NVARCHAR(100),
    [status] NVARCHAR(50),
    [estimatedArrival] DATETIME
);

CREATE TABLE [ReturnRequest] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [orderId] INT FOREIGN KEY REFERENCES [OrderTable](id),
    [userId] INT FOREIGN KEY REFERENCES [User](id),
    [reason] NVARCHAR(MAX),
    [status] NVARCHAR(20),
    [createdAt] DATETIME
);

CREATE TABLE [Bid] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [productId] INT FOREIGN KEY REFERENCES [Product](id),
    [bidderId] INT FOREIGN KEY REFERENCES [User](id),
    [amount] DECIMAL(10,2),
    [bidTime] DATETIME
);

CREATE TABLE [Review] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [productId] INT FOREIGN KEY REFERENCES [Product](id),
    [reviewerId] INT FOREIGN KEY REFERENCES [User](id),
    [rating] INT,
    [comment] NVARCHAR(MAX),
    [createdAt] DATETIME
);

CREATE TABLE [Message] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [senderId] INT FOREIGN KEY REFERENCES [User](id),
    [receiverId] INT FOREIGN KEY REFERENCES [User](id),
    [content] NVARCHAR(MAX),
    [timestamp] DATETIME
);

CREATE TABLE [Coupon] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [code] NVARCHAR(50),
    [discountPercent] DECIMAL(5,2),
    [startDate] DATETIME,
    [endDate] DATETIME,
    [maxUsage] INT,
    [productId] INT FOREIGN KEY REFERENCES [Product](id)
);

CREATE TABLE [Inventory] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [productId] INT FOREIGN KEY REFERENCES [Product](id),
    [quantity] INT,
    [lastUpdated] DATETIME
);

CREATE TABLE [Feedback] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [sellerId] INT FOREIGN KEY REFERENCES [User](id),
    [averageRating] DECIMAL(3,2),
    [totalReviews] INT,
    [positiveRate] DECIMAL(5,2)
);

CREATE TABLE [Dispute] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [orderId] INT FOREIGN KEY REFERENCES [OrderTable](id),
    [raisedBy] INT FOREIGN KEY REFERENCES [User](id),
    [description] NVARCHAR(MAX),
    [status] NVARCHAR(20),
    [resolution] NVARCHAR(MAX)
);

CREATE TABLE [Store] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [sellerId] INT FOREIGN KEY REFERENCES [User](id),
    [storeName] NVARCHAR(100),
    [description] NVARCHAR(MAX),
    [bannerImageURL] NVARCHAR(MAX)
);
GO

/* ============================================================================
   PHAN 2: CAC BANG MO RONG RIENG CHO NHOM 3 (ADMIN PORTAL)
   Khong sua doi 17 bang goc, bo sung day du nghiep vu phan quyen, 2FA, IP,
   duyet/khoa user, an/xoa san pham, dieu phoi khieu nai, log ma hoa & thong bao.
   ============================================================================ */

CREATE TABLE [AdminAccountProfile] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [userId] INT NOT NULL UNIQUE FOREIGN KEY REFERENCES [User](id),
    [adminType] NVARCHAR(20) NOT NULL,          -- 'SuperAdmin', 'Monitor', 'Support'
    [twoFactorSecret] NVARCHAR(100) NULL,       -- Base32 secret cho Google Authenticator
    [isTwoFactorEnabled] BIT NOT NULL DEFAULT 0,
    [allowedIps] NVARCHAR(255) NULL,            -- VD: '127.0.0.1,::1,192.168.1.0/24'
    [lastLoginAt] DATETIME NULL,
    [lastLoginIp] NVARCHAR(50) NULL
);

CREATE TABLE [UserModeration] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [userId] INT NOT NULL UNIQUE FOREIGN KEY REFERENCES [User](id),
    [approvalStatus] NVARCHAR(20) NOT NULL DEFAULT 'Approved', -- 'Pending', 'Approved', 'Rejected'
    [isLocked] BIT NOT NULL DEFAULT 0,
    [lockReason] NVARCHAR(500) NULL,
    [moderatedByAdminId] INT NULL FOREIGN KEY REFERENCES [User](id),
    [moderatedAt] DATETIME NULL,
    [registeredAt] DATETIME NOT NULL DEFAULT GETDATE()
);

CREATE TABLE [ProductModeration] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [productId] INT NOT NULL UNIQUE FOREIGN KEY REFERENCES [Product](id),
    [moderationStatus] NVARCHAR(20) NOT NULL DEFAULT 'Active', -- 'Active', 'Hidden', 'Removed'
    [violationReason] NVARCHAR(500) NULL,
    [moderatedByAdminId] INT NULL FOREIGN KEY REFERENCES [User](id),
    [moderatedAt] DATETIME NULL
);

CREATE TABLE [ReviewModeration] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [reviewId] INT NOT NULL UNIQUE FOREIGN KEY REFERENCES [Review](id),
    [isHidden] BIT NOT NULL DEFAULT 0,
    [moderationNote] NVARCHAR(500) NULL,
    [moderatedByAdminId] INT NULL FOREIGN KEY REFERENCES [User](id),
    [moderatedAt] DATETIME NULL
);

CREATE TABLE [DisputeAssignment] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [disputeId] INT NOT NULL UNIQUE FOREIGN KEY REFERENCES [Dispute](id),
    [assignedAdminId] INT NULL FOREIGN KEY REFERENCES [User](id),   -- Support Admin duoc dieu phoi
    [assignedByAdminId] INT NULL FOREIGN KEY REFERENCES [User](id), -- Nguoi dieu phoi
    [assignedAt] DATETIME NULL,
    [resolvedAt] DATETIME NULL,
    [createdAt] DATETIME NOT NULL DEFAULT GETDATE(),
    [adminNotes] NVARCHAR(MAX) NULL
);

CREATE TABLE [SensitiveAuditLog] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [adminId] INT NOT NULL FOREIGN KEY REFERENCES [User](id),
    [actionType] NVARCHAR(50) NOT NULL,         -- 'LOCK_USER', 'RESOLVE_DISPUTE', 'HIDE_PRODUCT', ...
    [targetEntity] NVARCHAR(50) NOT NULL,       -- 'User', 'Product', 'Dispute', 'ReturnRequest', ...
    [targetId] INT NULL,
    [ipAddress] NVARCHAR(50) NULL,
    [encryptedPayload] NVARCHAR(MAX) NOT NULL,  -- Chuoi da duoc ma hoa AES/DataProtection
    [createdAt] DATETIME NOT NULL DEFAULT GETDATE()
);

CREATE TABLE [SystemAnnouncement] (
    [id] INT IDENTITY(1,1) PRIMARY KEY,
    [title] NVARCHAR(255) NOT NULL,
    [contentHtml] NVARCHAR(MAX) NOT NULL,
    [targetGroup] NVARCHAR(30) NOT NULL,        -- 'All', 'Sellers', 'Buyers', 'SingleUser'
    [targetEmail] NVARCHAR(100) NULL,
    [recipientCount] INT NOT NULL DEFAULT 0,
    [sentByAdminId] INT NOT NULL FOREIGN KEY REFERENCES [User](id),
    [sentAt] DATETIME NOT NULL DEFAULT GETDATE()
);

-- Bang chuan cua Microsoft.AspNetCore.DataProtection.EntityFrameworkCore (phuc vu Nginx/K8s)
CREATE TABLE [DataProtectionKeys] (
    [Id] INT IDENTITY(1,1) PRIMARY KEY,
    [FriendlyName] NVARCHAR(MAX) NULL,
    [Xml] NVARCHAR(MAX) NULL
);
GO

/* ============================================================================
   PHAN 3: SEED DATA CHUAN CHI & DAY DU CHO TAT CA CHUC NANG NHOM 3
   Tat ca User dung chung mat khau: 123456
   ============================================================================ */

DECLARE @Now DATETIME = GETDATE();
DECLARE @PwdHash NVARCHAR(255) = N'AQAAAAIAAYagAAAAEBgCVH82QyaCph+j9z0YcCxwrecbMwPa7Jk40up84lmMbd6YFvArlr/yvTZtdnBGcQ==';

-- 1. SEED USERS (4 Admin + 4 Seller + 7 Buyer = 15 Users)
SET IDENTITY_INSERT [User] ON;
INSERT INTO [User] ([id], [username], [email], [password], [role], [avatarURL]) VALUES
-- 4 Admin
(1,  N'superadmin',     N'superadmin@ebayclone.vn', @PwdHash, N'Admin',  N'https://ui-avatars.com/api/?name=Super+Admin&background=1B365D&color=fff'),
(2,  N'monitor_admin',  N'monitor@ebayclone.vn',    @PwdHash, N'Admin',  N'https://ui-avatars.com/api/?name=Monitor&background=2563EB&color=fff'),
(3,  N'support1',       N'support1@ebayclone.vn',   @PwdHash, N'Admin',  N'https://ui-avatars.com/api/?name=Support+1&background=059669&color=fff'),
(4,  N'support2',       N'support2@ebayclone.vn',   @PwdHash, N'Admin',  N'https://ui-avatars.com/api/?name=Support+2&background=0D9488&color=fff'),
-- 4 Seller
(5,  N'techworld_vn',   N'seller1@ebayclone.vn',    @PwdHash, N'Seller', N'https://ui-avatars.com/api/?name=Tech+World&background=4F46E5&color=fff'),
(6,  N'fashionhub',     N'seller2@ebayclone.vn',    @PwdHash, N'Seller', N'https://ui-avatars.com/api/?name=Fashion+Hub&background=DB2777&color=fff'),
(7,  N'cheapdeals_99',  N'seller3@ebayclone.vn',    @PwdHash, N'Seller', N'https://ui-avatars.com/api/?name=Cheap+Deals&background=D97706&color=fff'),
(8,  N'newshop_pending',N'seller4@ebayclone.vn',    @PwdHash, N'Seller', N'https://ui-avatars.com/api/?name=New+Shop&background=64748B&color=fff'),
-- 7 Buyer
(9,  N'nguyenvanan',    N'buyer1@ebayclone.vn',     @PwdHash, N'Buyer',  N'https://ui-avatars.com/api/?name=Van+An&background=0284C7&color=fff'),
(10, N'tranthibinh',    N'buyer2@ebayclone.vn',     @PwdHash, N'Buyer',  N'https://ui-avatars.com/api/?name=Thi+Binh&background=7C3AED&color=fff'),
(11, N'leminhcuong',    N'buyer3@ebayclone.vn',     @PwdHash, N'Buyer',  N'https://ui-avatars.com/api/?name=Minh+Cuong&background=16A34A&color=fff'),
(12, N'phamhoangdung',  N'buyer4@ebayclone.vn',     @PwdHash, N'Buyer',  N'https://ui-avatars.com/api/?name=Hoang+Dung&background=EA580C&color=fff'),
(13, N'vothimai',       N'buyer5@ebayclone.vn',     @PwdHash, N'Buyer',  N'https://ui-avatars.com/api/?name=Thi+Mai&background=9333EA&color=fff'),
(14, N'buyer_pending',  N'buyer6@ebayclone.vn',     @PwdHash, N'Buyer',  N'https://ui-avatars.com/api/?name=Buyer+Pending&background=64748B&color=fff'),
(15, N'buyer_locked',   N'buyer7@ebayclone.vn',     @PwdHash, N'Buyer',  N'https://ui-avatars.com/api/?name=Buyer+Locked&background=DC2626&color=fff');
SET IDENTITY_INSERT [User] OFF;

-- 2. SEED ADMIN PROFILES (3 Role: SuperAdmin, Monitor, Support)
INSERT INTO [AdminAccountProfile] ([userId], [adminType], [twoFactorSecret], [isTwoFactorEnabled], [allowedIps], [lastLoginAt], [lastLoginIp]) VALUES
(1, N'SuperAdmin', N'JBSWY3DPEHPK3PXP', 1, N'127.0.0.1,::1,192.168.1.0/24', DATEADD(HOUR, -2, @Now), N'127.0.0.1'),
(2, N'Monitor',    N'KRSXG5CTMVRXEZLU', 0, N'127.0.0.1,::1',                DATEADD(DAY, -1, @Now),  N'127.0.0.1'),
(3, N'Support',    N'MZXW6YTBOI======', 0, N'127.0.0.1,::1',                DATEADD(HOUR, -5, @Now), N'127.0.0.1'),
(4, N'Support',    N'NBSWY3DPFQQHO33S', 0, N'127.0.0.1,::1',                DATEADD(DAY, -2, @Now),  N'127.0.0.1');

-- 3. SEED USER MODERATION (Trang thai duyet, khoa, ngay dang ky de ve bieu do)
INSERT INTO [UserModeration] ([userId], [approvalStatus], [isLocked], [lockReason], [moderatedByAdminId], [moderatedAt], [registeredAt]) VALUES
(1,  N'Approved', 0, NULL, 1, DATEADD(DAY, -250, @Now), DATEADD(DAY, -250, @Now)),
(2,  N'Approved', 0, NULL, 1, DATEADD(DAY, -240, @Now), DATEADD(DAY, -240, @Now)),
(3,  N'Approved', 0, NULL, 1, DATEADD(DAY, -230, @Now), DATEADD(DAY, -230, @Now)),
(4,  N'Approved', 0, NULL, 1, DATEADD(DAY, -180, @Now), DATEADD(DAY, -180, @Now)),
(5,  N'Approved', 0, NULL, 1, DATEADD(DAY, -200, @Now), DATEADD(DAY, -200, @Now)),
(6,  N'Approved', 0, NULL, 3, DATEADD(DAY, -150, @Now), DATEADD(DAY, -150, @Now)),
(7,  N'Approved', 0, NULL, 3, DATEADD(DAY, -95, @Now),  DATEADD(DAY, -95, @Now)),
(8,  N'Pending',  0, NULL, NULL, NULL,                 DATEADD(HOUR, -6, @Now)),   -- Seller cho duyet
(9,  N'Approved', 0, NULL, 3, DATEADD(DAY, -120, @Now), DATEADD(DAY, -120, @Now)),
(10, N'Approved', 0, NULL, 3, DATEADD(DAY, -70, @Now),  DATEADD(DAY, -70, @Now)),
(11, N'Approved', 0, NULL, 3, DATEADD(DAY, -25, @Now),  DATEADD(DAY, -25, @Now)),
(12, N'Approved', 0, NULL, 4, DATEADD(DAY, -8, @Now),   DATEADD(DAY, -8, @Now)),
(13, N'Approved', 0, NULL, 4, DATEADD(DAY, -1, @Now),   DATEADD(DAY, -1, @Now)),
(14, N'Pending',  0, NULL, NULL, NULL,                 DATEADD(HOUR, -3, @Now)),   -- Buyer cho duyet
(15, N'Approved', 1, N'Dat don ao va spam danh gia tieu cuc nhieu lan.', 3, DATEADD(DAY, -4, @Now), DATEADD(DAY, -45, @Now)); -- Da bi khoa

-- 4. SEED ADDRESSES
SET IDENTITY_INSERT [Address] ON;
INSERT INTO [Address] ([id], [userId], [fullName], [phone], [street], [city], [state], [country], [isDefault]) VALUES
(1, 9,  N'Nguyen Van An',   N'0901234501', N'123 Le Loi, Quan 1',           N'Ho Chi Minh', N'HCM',     N'Vietnam', 1),
(2, 9,  N'Nguyen Van An',   N'0901234501', N'45 Nguyen Hue, Quan 1',         N'Ho Chi Minh', N'HCM',     N'Vietnam', 0),
(3, 10, N'Tran Thi Binh',   N'0901234502', N'88 Tran Duy Hung, Cau Giay',    N'Ha Noi',      N'HN',      N'Vietnam', 1),
(4, 11, N'Le Minh Cuong',   N'0901234503', N'15 Bach Dang, Hai Chau',        N'Da Nang',     N'DN',      N'Vietnam', 1),
(5, 12, N'Pham Hoang Dung', N'0901234504', N'220 Vo Van Ngan, Thu Duc',      N'Ho Chi Minh', N'HCM',     N'Vietnam', 1),
(6, 13, N'Vo Thi Mai',      N'0901234505', N'12 Hoa Binh, Ninh Kieu',        N'Can Tho',     N'CT',      N'Vietnam', 1),
(7, 15, N'Tai Khoan Bi Khoa',N'0909999999',N'999 Duong Ao, Quan 12',         N'Ho Chi Minh', N'HCM',     N'Vietnam', 1);
SET IDENTITY_INSERT [Address] OFF;

-- 5. SEED STORES
SET IDENTITY_INSERT [Store] ON;
INSERT INTO [Store] ([id], [sellerId], [storeName], [description], [bannerImageURL]) VALUES
(1, 5, N'TechWorld Official', N'Chuyen laptop, linh kien PC va phu kien cong nghe chinh hang.', N'https://placehold.co/1200x300/1B365D/FFF?text=TechWorld+Official'),
(2, 6, N'FashionHub Studio',  N'Thoi trang tre trung, giay sneaker va phu kien.',             N'https://placehold.co/1200x300/DB2777/FFF?text=FashionHub'),
(3, 7, N'CheapDeals 99',      N'Hang gia re thanh ly va do cu gia soc.',                       N'https://placehold.co/1200x300/D97706/FFF?text=CheapDeals+99'),
(4, 8, N'NewShop Electronics',N'Cua hang dien tu moi dang ky cho xet duyet.',                 N'https://placehold.co/1200x300/64748B/FFF?text=NewShop');
SET IDENTITY_INSERT [Store] OFF;

-- 6. SEED CATEGORIES (6 danh muc)
SET IDENTITY_INSERT [Category] ON;
INSERT INTO [Category] ([id], [name]) VALUES
(1, N'Electronics & Laptops'),
(2, N'Smartphones & Accessories'),
(3, N'Fashion & Sneakers'),
(4, N'Home & Kitchen'),
(5, N'Gaming & Consoles'),
(6, N'Collectibles & Antiques');
SET IDENTITY_INSERT [Category] OFF;

-- 7. SEED PRODUCTS (16 san pham: co Mua ngay, Dau gia, San pham vi pham cho Monitor xu ly)
SET IDENTITY_INSERT [Product] ON;
INSERT INTO [Product] ([id], [title], [description], [price], [images], [categoryId], [sellerId], [isAuction], [auctionEndTime]) VALUES
(1,  N'Apple MacBook Pro M3 14-inch 16GB/512GB', N'Hang chinh hang Apple VN, fullbox bao hanh 12 thang.', 1599.00, N'https://placehold.co/400x300?text=MacBook+Pro+M3', 1, 5, 0, NULL),
(2,  N'Logitech MX Master 3S Wireless Mouse',    N'Chuot khong day van phong cao cap, ket noi 3 thiet bi.', 99.50,  N'https://placehold.co/400x300?text=MX+Master+3S',   1, 5, 0, NULL),
(3,  N'Sony WH-1000XM5 Noise Canceling Headphones',N'Tai nghe chong on chu dong dinh cao.',                  349.00, N'https://placehold.co/400x300?text=Sony+XM5',       2, 5, 0, NULL),
(4,  N'iPhone 15 Pro Max 256GB Natural Titanium',N'May dep 99%, pin 98%, day du phu kien.',               1099.00,N'https://placehold.co/400x300?text=iPhone+15+PM',   2, 5, 0, NULL),
(5,  N'Sony PlayStation 5 Slim Disc Edition',    N'May choi game PS5 ban dia chinh hang Sony.',             479.00, N'https://placehold.co/400x300?text=PS5+Slim',       5, 5, 0, NULL),
(6,  N'Nintendo Switch OLED Mario Red Edition',  N'May choi game cam tay man hinh OLED ruc ro.',           329.00, N'https://placehold.co/400x300?text=Switch+OLED',    5, 5, 0, NULL),
(7,  N'Nike Air Jordan 1 Retro High OG',         N'Giay sneaker chinh hang size 42, fullbox.',              210.00, N'https://placehold.co/400x300?text=Jordan+1+OG',    3, 6, 0, NULL),
(8,  N'Uniqlo Ultra Light Down Jacket',          N'Ao khoac long vu sieu nhe, chong nuoc nhe.',             79.00,  N'https://placehold.co/400x300?text=Down+Jacket',    3, 6, 0, NULL),
(9,  N'Lego Star Wars Millennium Falcon Collector',N'Bo lap rap suu tam phien ban gioi han (Dau gia).',     450.00, N'https://placehold.co/400x300?text=Lego+Falcon',    6, 5, 1, DATEADD(DAY, 5, @Now)),
(10, N'Dong ho co Seiko 5 Vintage 1978',         N'May co automatic nguyen zin nhat ban (Dau gia).',        180.00, N'https://placehold.co/400x300?text=Seiko+1978',     6, 6, 1, DATEADD(DAY, 2, @Now)),
(11, N'Noi chien khong dau Philips XL 6.2L',     N'Cong nghe Rapid Air giam 90% dau mo.',                   145.00, N'https://placehold.co/400x300?text=Airfryer',       4, 6, 0, NULL),
(12, N'Ban phim co Keychron Q1 Pro QMK/VIA',     N'Khung nhom CNC, switch Banana, ket noi Bluetooth.',    195.00, N'https://placehold.co/400x300?text=Keychron+Q1',    1, 5, 0, NULL),
-- San pham co van de de demo Monitor an/xoa
(13, N'Sac du phong 50000mAh gia sieu re khong nhan mac', N'Hang noi dia gia re khong bao hanh.',             19.00,  N'https://placehold.co/400x300?text=Powerbank',      2, 7, 0, NULL),
(14, N'[VI PHAM] Tai nghe AirPods Pro Super Fake 1:1',    N'Hang nhai thuong hieu Apple giao luu gia re.',   25.00,  N'https://placehold.co/400x300?text=Fake+AirPods',   2, 7, 0, NULL),
(15, N'[VI PHAM] Thuoc giam can than toc khong nguon goc',N'San pham cam kinh doanh tren san.',             35.00,  N'https://placehold.co/400x300?text=Banned+Item',    4, 7, 0, NULL),
(16, N'USB 2TB gia 99k hang trung bay (nghi ngo lua dao)',N'Dung luong ao, can Monitor kiem duyet va an.',   4.50,   N'https://placehold.co/400x300?text=Scam+USB+2TB',   1, 7, 0, NULL);
SET IDENTITY_INSERT [Product] OFF;

-- 8. SEED PRODUCT MODERATION
INSERT INTO [ProductModeration] ([productId], [moderationStatus], [violationReason], [moderatedByAdminId], [moderatedAt]) VALUES
(1,  N'Active',  NULL, 2, DATEADD(DAY, -100, @Now)),
(2,  N'Active',  NULL, 2, DATEADD(DAY, -100, @Now)),
(3,  N'Active',  NULL, 2, DATEADD(DAY, -90, @Now)),
(4,  N'Active',  NULL, 2, DATEADD(DAY, -80, @Now)),
(5,  N'Active',  NULL, 2, DATEADD(DAY, -70, @Now)),
(6,  N'Active',  NULL, 2, DATEADD(DAY, -60, @Now)),
(7,  N'Active',  NULL, 2, DATEADD(DAY, -60, @Now)),
(8,  N'Active',  NULL, 2, DATEADD(DAY, -50, @Now)),
(9,  N'Active',  NULL, 2, DATEADD(DAY, -10, @Now)),
(10, N'Active',  NULL, 2, DATEADD(DAY, -10, @Now)),
(11, N'Active',  NULL, 2, DATEADD(DAY, -30, @Now)),
(12, N'Active',  NULL, 2, DATEADD(DAY, -20, @Now)),
(13, N'Active',  NULL, NULL, NULL),
(14, N'Hidden',  N'Vi pham ban quyen thuong hieu Apple (hang gia/nhai).', 2, DATEADD(DAY, -3, @Now)),
(15, N'Removed', N'Mat hang cam kinh doanh theo chinh sach an toan san.',  1, DATEADD(DAY, -5, @Now)),
(16, N'Active',  N'He thong tu dong gan co nghi van gia bat thuong - cho Monitor xu ly.', NULL, NULL);

-- 9. SEED INVENTORY & COUPONS & BIDS
INSERT INTO [Inventory] ([productId], [quantity], [lastUpdated]) VALUES
(1, 12, @Now), (2, 45, @Now), (3, 20, @Now), (4, 8, @Now),
(5, 15, @Now), (6, 18, @Now), (7, 10, @Now), (8, 35, @Now),
(9, 1, @Now),  (10, 1, @Now), (11, 22, @Now),(12, 14, @Now),
(13, 50, @Now),(14, 0, @Now), (15, 0, @Now), (16, 100, @Now);

INSERT INTO [Coupon] ([code], [discountPercent], [startDate], [endDate], [maxUsage], [productId]) VALUES
(N'TECH10',  10.00, DATEADD(DAY, -30, @Now), DATEADD(DAY, 30, @Now), 100, 1),
(N'SONY15',  15.00, DATEADD(DAY, -15, @Now), DATEADD(DAY, 15, @Now), 50,  3),
(N'SNEAKER5', 5.00, DATEADD(DAY, -10, @Now), DATEADD(DAY, 20, @Now), 30,  7);

INSERT INTO [Bid] ([productId], [bidderId], [amount], [bidTime]) VALUES
(9,  9,  460.00, DATEADD(DAY, -2, @Now)),
(9,  10, 485.00, DATEADD(DAY, -1, @Now)),
(9,  11, 510.00, DATEADD(HOUR, -4, @Now)),
(10, 12, 190.00, DATEADD(DAY, -1, @Now)),
(10, 9,  215.00, DATEADD(HOUR, -2, @Now));

-- 10. SEED ORDERS (18 don hang trai deu Ngay/Thang/Quy de Dashboard co so lieu dep)
SET IDENTITY_INSERT [OrderTable] ON;
INSERT INTO [OrderTable] ([id], [buyerId], [addressId], [orderDate], [totalPrice], [status]) VALUES
-- Quy truoc / Nhieu thang truoc
(1,  9,  1, DATEADD(DAY, -210, @Now), 1599.00, N'Completed'),
(2,  10, 3, DATEADD(DAY, -175, @Now), 349.00,  N'Completed'),
(3,  11, 4, DATEADD(DAY, -140, @Now), 479.00,  N'Completed'),
(4,  12, 5, DATEADD(DAY, -105, @Now), 289.00,  N'Completed'),
(5,  9,  2, DATEADD(DAY, -75,  @Now), 1099.00, N'Completed'),
(6,  10, 3, DATEADD(DAY, -55,  @Now), 329.00,  N'Completed'),
(7,  11, 4, DATEADD(DAY, -40,  @Now), 195.00,  N'Completed'),
-- Thang nay & Gan day
(8,  12, 5, DATEADD(DAY, -22,  @Now), 210.00,  N'Completed'),
(9,  13, 6, DATEADD(DAY, -16,  @Now), 145.00,  N'Completed'),
(10, 9,  1, DATEADD(DAY, -12,  @Now), 349.00,  N'Disputed'),   -- Co khieu nai Resolved Refund
(11, 10, 3, DATEADD(DAY, -9,   @Now), 99.50,   N'Disputed'),   -- Co khieu nai Resolved Dismissed
(12, 11, 4, DATEADD(DAY, -6,   @Now), 479.00,  N'Disputed'),   -- Dang xu ly boi support1
(13, 12, 5, DATEADD(DAY, -4,   @Now), 19.00,   N'Disputed'),   -- Dang xu ly boi support2
(14, 13, 6, DATEADD(DAY, -2,   @Now), 1599.00, N'Disputed'),   -- Moi mo, cho dieu phoi!
(15, 9,  1, DATEADD(DAY, -2,   @Now), 79.00,   N'Shipping'),
(16, 10, 3, DATEADD(DAY, -1,   @Now), 294.50,  N'Paid'),
(17, 11, 4, DATEADD(HOUR, -5,  @Now), 329.00,  N'Paid'),       -- Hom nay
(18, 13, 6, DATEADD(HOUR, -1,  @Now), 195.00,  N'Pending');    -- Hom nay
SET IDENTITY_INSERT [OrderTable] OFF;

-- 11. SEED ORDER ITEMS
INSERT INTO [OrderItem] ([orderId], [productId], [quantity], [unitPrice]) VALUES
(1,  1,  1, 1599.00),
(2,  3,  1, 349.00),
(3,  5,  1, 479.00),
(4,  7,  1, 210.00), (4,  8,  1, 79.00),
(5,  4,  1, 1099.00),
(6,  6,  1, 329.00),
(7,  12, 1, 195.00),
(8,  7,  1, 210.00),
(9,  11, 1, 145.00),
(10, 3,  1, 349.00),
(11, 2,  1, 99.50),
(12, 5,  1, 479.00),
(13, 13, 1, 19.00),
(14, 1,  1, 1599.00),
(15, 8,  1, 79.00),
(16, 2,  1, 99.50), (16, 12, 1, 195.00),
(17, 6,  1, 329.00),
(18, 12, 1, 195.00);

-- 12. SEED PAYMENTS
INSERT INTO [Payment] ([orderId], [userId], [amount], [method], [status], [paidAt]) VALUES
(1,  9,  1599.00, N'PayPal', N'Completed', DATEADD(DAY, -210, @Now)),
(2,  10, 349.00,  N'PayPal', N'Completed', DATEADD(DAY, -175, @Now)),
(3,  11, 479.00,  N'PayPal', N'Completed', DATEADD(DAY, -140, @Now)),
(4,  12, 289.00,  N'COD',    N'Completed', DATEADD(DAY, -100, @Now)),
(5,  9,  1099.00, N'PayPal', N'Completed', DATEADD(DAY, -75,  @Now)),
(6,  10, 329.00,  N'PayPal', N'Completed', DATEADD(DAY, -55,  @Now)),
(7,  11, 195.00,  N'COD',    N'Completed', DATEADD(DAY, -36,  @Now)),
(8,  12, 210.00,  N'PayPal', N'Completed', DATEADD(DAY, -22,  @Now)),
(9,  13, 145.00,  N'COD',    N'Completed', DATEADD(DAY, -13,  @Now)),
(10, 9,  349.00,  N'PayPal', N'Refunded',  DATEADD(DAY, -12,  @Now)),
(11, 10, 99.50,   N'PayPal', N'Completed', DATEADD(DAY, -9,   @Now)),
(12, 11, 479.00,  N'PayPal', N'Completed', DATEADD(DAY, -6,   @Now)),
(13, 12, 19.00,   N'COD',    N'Completed', DATEADD(DAY, -4,   @Now)),
(14, 13, 1599.00, N'PayPal', N'Completed', DATEADD(DAY, -2,   @Now)),
(15, 9,  79.00,   N'COD',    N'Pending',   NULL),
(16, 10, 294.50,  N'PayPal', N'Completed', DATEADD(DAY, -1,   @Now)),
(17, 11, 329.00,  N'PayPal', N'Completed', DATEADD(HOUR, -5,  @Now)),
(18, 13, 195.00,  N'PayPal', N'Pending',   NULL);

-- 13. SEED SHIPPING INFO
INSERT INTO [ShippingInfo] ([orderId], [carrier], [trackingNumber], [status], [estimatedArrival]) VALUES
(1,  N'DHL Express', N'DHLVN000101', N'Delivered',  DATEADD(DAY, -206, @Now)),
(2,  N'GHN',         N'GHN8829102',  N'Delivered',  DATEADD(DAY, -171, @Now)),
(3,  N'ViettelPost', N'VTP7712003',  N'Delivered',  DATEADD(DAY, -136, @Now)),
(4,  N'GHTK',        N'GHTK551004',  N'Delivered',  DATEADD(DAY, -100, @Now)),
(5,  N'DHL Express', N'DHLVN000105', N'Delivered',  DATEADD(DAY, -71,  @Now)),
(6,  N'GHN',         N'GHN8829106',  N'Delivered',  DATEADD(DAY, -51,  @Now)),
(7,  N'ViettelPost', N'VTP7712007',  N'Delivered',  DATEADD(DAY, -36,  @Now)),
(8,  N'GHN',         N'GHN8829108',  N'Delivered',  DATEADD(DAY, -19,  @Now)),
(9,  N'GHTK',        N'GHTK551009',  N'Delivered',  DATEADD(DAY, -13,  @Now)),
(10, N'GHN',         N'GHN8829110',  N'Returned',   DATEADD(DAY, -8,   @Now)),
(11, N'ViettelPost', N'VTP7712011',  N'Delivered',  DATEADD(DAY, -6,   @Now)),
(12, N'DHL Express', N'DHLVN000112', N'Delivered',  DATEADD(DAY, -3,   @Now)),
(13, N'GHTK',        N'GHTK551013',  N'Delivered',  DATEADD(DAY, -2,   @Now)),
(14, N'DHL Express', N'DHLVN000114', N'In Transit', DATEADD(DAY, 1,    @Now)),
(15, N'GHN',         N'GHN8829115',  N'In Transit', DATEADD(DAY, 2,    @Now)),
(16, N'ViettelPost', N'VTP7712016',  N'Preparing',  DATEADD(DAY, 3,    @Now)),
(17, N'GHN',         N'GHN8829117',  N'Preparing',  DATEADD(DAY, 3,    @Now));

-- 14. SEED DISPUTES (5 khieu nai: Open, Under Review, Resolved) & DISPUTE ASSIGNMENTS
SET IDENTITY_INSERT [Dispute] ON;
INSERT INTO [Dispute] ([id], [orderId], [raisedBy], [description], [status], [resolution]) VALUES
(1, 10, 9,  N'Tai nghe Sony XM5 bi re loa ben phai khi moi mo hop.', N'Resolved',     N'Chap nhan hoan tien 100% cho Buyer sau khi kiem tra video mo hop.'),
(2, 11, 10, N'Khach bao thieu cap sac nhung anh dong goi cua Seller cho thay co day du.', N'Resolved', N'Bac bo khieu nai do Seller cung cap du bang chung video dong hang.'),
(3, 12, 11, N'Hop PS5 bi mop goc va thieu tay cam thu hai nhu mo ta.', N'Under Review', NULL),
(4, 13, 12, N'Sac du phong khong vao dien, dung luong thuc te chi duoc 1 lan sac.', N'Under Review', NULL),
(5, 14, 13, N'Don hang gia tri cao bi tre giao qua han ma trang thai van dung yen.', N'Open', NULL);
SET IDENTITY_INSERT [Dispute] OFF;

INSERT INTO [DisputeAssignment] ([disputeId], [assignedAdminId], [assignedByAdminId], [assignedAt], [resolvedAt], [createdAt], [adminNotes]) VALUES
(1, 3, 1, DATEADD(DAY, -10, @Now), DATEADD(DAY, -9, @Now), DATEADD(DAY, -11, @Now), N'Da kiem tra video mo hop va hoan tien qua PayPal.'),
(2, 4, 1, DATEADD(DAY, -7,  @Now), DATEADD(DAY, -6, @Now), DATEADD(DAY, -8,  @Now), N'Da doi chieu bien ban dong goi cua TechWorld Official.'),
(3, 3, 1, DATEADD(DAY, -3,  @Now), NULL,                   DATEADD(DAY, -4,  @Now), N'Dang cho Seller gui phan hoi trong 24h.'),
(4, 4, 3, DATEADD(DAY, -2,  @Now), NULL,                   DATEADD(DAY, -3,  @Now), N'Yeu cau Seller CheapDeals 99 cung cap hoa don nhap.'),
(5, NULL, NULL, NULL,              NULL,                   DATEADD(DAY, -1,  @Now), N'Khieu nai moi, cho SuperAdmin hoac Support dieu phoi.');

-- 15. SEED RETURN REQUESTS (5 yeu cau hoan tra: 2 Pending, 2 Approved, 1 Rejected)
INSERT INTO [ReturnRequest] ([orderId], [userId], [reason], [status], [createdAt]) VALUES
(10, 9,  N'San pham bi loi am thanh ben phai, mong muon tra hang hoan tien.', N'Approved', DATEADD(DAY, -11, @Now)),
(8,  12, N'Giay rong hon size thuc te 1 so, xin doi hoac hoan tra con nguyen tem.', N'Approved', DATEADD(DAY, -18, @Now)),
(11, 10, N'Khong thich mau sac san pham nua du dung mo ta.',                    N'Rejected', DATEADD(DAY, -7,  @Now)),
(12, 11, N'May PS5 co dau hieu da qua su dung, hop rach tem niem phong.',       N'Pending',  DATEADD(DAY, -3,  @Now)),
(13, 12, N'Sac du phong nong bat thuong khi cam sac.',                           N'Pending',  DATEADD(DAY, -1,  @Now));

-- 16. SEED REVIEWS & REVIEW MODERATION & SELLER FEEDBACK
SET IDENTITY_INSERT [Review] ON;
INSERT INTO [Review] ([id], [productId], [reviewerId], [rating], [comment], [createdAt]) VALUES
(1,  1,  9,  5, N'MacBook Pro M3 chay cuc ky muot, dong goi can than, giao nhanh.', DATEADD(DAY, -200, @Now)),
(2,  3,  10, 5, N'Chong on Sony XM5 qua dinh, rat dang tien.',                     DATEADD(DAY, -168, @Now)),
(3,  5,  11, 5, N'PS5 Slim chinh hang, choi game muot ma, shop ho tro nhiet tinh.',DATEADD(DAY, -130, @Now)),
(4,  7,  12, 4, N'Giay dep dung form, chi co hop hoi mop nhe luc van chuyen.',     DATEADD(DAY, -95,  @Now)),
(5,  4,  9,  5, N'iPhone 15 Pro Max dep nhu moi, pin dung rat trau.',              DATEADD(DAY, -68,  @Now)),
(6,  6,  10, 5, N'Switch OLED man hinh dep, mua tang con nho rat thich.',          DATEADD(DAY, -48,  @Now)),
(7,  13, 12, 1, N'Chat luong qua te, sac du phong khong du dung luong cam ket.',   DATEADD(DAY, -3,   @Now)),
(8,  13, 11, 1, N'Shop CheapDeals ban hang kem chat luong, khong tra loi tin nhan.',DATEADD(DAY, -2,  @Now)),
(9,  2,  15, 1, N'CLICK NGAY http://spam-scam-link.example DE NHAN CODE 500K MIEN PHI!!!', DATEADD(DAY, -5, @Now)),
(10, 12, 15, 1, N'Binh luan tho tuc chui boi spam quang cao co bac lua dao.',      DATEADD(DAY, -1,   @Now));
SET IDENTITY_INSERT [Review] OFF;

INSERT INTO [ReviewModeration] ([reviewId], [isHidden], [moderationNote], [moderatedByAdminId], [moderatedAt]) VALUES
(9,  1, N'Chua duong dan lua dao (phishing link).', 2, DATEADD(DAY, -4, @Now)),
(10, 0, N'Cho Monitor kiem tra va an binh luan vi pham ngon tu.', NULL, NULL);

INSERT INTO [Feedback] ([sellerId], [averageRating], [totalReviews], [positiveRate]) VALUES
(5, 4.85, 124, 98.00), -- Seller uy tin cao
(6, 4.20, 48,  86.00), -- Seller binh thuong
(7, 2.60, 19,  54.00), -- Seller ty le tich cuc thap (< 70%) -> Canh bao!
(8, 0.00, 0,   0.00);  -- Seller moi cho duyet

-- 17. SEED MESSAGES (Bang chung chat giua Buyer va Seller de Admin tham khao khi xu Dispute)
INSERT INTO [Message] ([senderId], [receiverId], [content], [timestamp]) VALUES
(11, 5, N'Chao shop, don PS5 cua minh mo ra thay thieu tay cam thu 2 a?', DATEADD(DAY, -4, @Now)),
(5,  11,N'Da chao ban, ban cho shop xin ma don de kiem tra lai kho dong goi nhe.', DATEADD(DAY, -4, @Now)),
(12, 7, N'Sac du phong mua hom qua cam khong len den bao shop oi.', DATEADD(DAY, -3, @Now)),
(7,  12,N'Hang gia re khong bao hanh doi tra nha ban.', DATEADD(DAY, -2, @Now));

-- 18. SEED SYSTEM ANNOUNCEMENTS & INITIAL AUDIT LOGS
INSERT INTO [SystemAnnouncement] ([title], [contentHtml], [targetGroup], [targetEmail], [recipientCount], [sentByAdminId], [sentAt]) VALUES
(N'Thong bao bao tri he thong dinh ky', N'<p>He thong se nang cap bao mat tu 02:00 - 02:30 sang Chu Nhat.</p>', N'All', NULL, 11, 1, DATEADD(DAY, -15, @Now)),
(N'Canh bao chinh sach hang gia/nhai doi voi Nguoi ban', N'<p>Vui long khong dang ban san pham vi pham ban quyen. Tai khoan vi pham se bi khoa vinh vien.</p>', N'Sellers', NULL, 3, 1, DATEADD(DAY, -3, @Now));

INSERT INTO [SensitiveAuditLog] ([adminId], [actionType], [targetEntity], [targetId], [ipAddress], [encryptedPayload], [createdAt]) VALUES
(3, N'LOCK_USER',      N'User',    15, N'127.0.0.1', N'SAMPLE_BASE64_ENC:eyJ1c2VySWQiOjE1LCJhY3Rpb24iOiJMT0NLX1VTRVIiLCJyZWFzb24iOiJTcGFtIGRvbiBhbyJ9', DATEADD(DAY, -4, @Now)),
(2, N'HIDE_PRODUCT',   N'Product', 14, N'127.0.0.1', N'SAMPLE_BASE64_ENC:eyJwcm9kdWN0SWQiOjE0LCJzdGF0dXMiOiJIaWRkZW4iLCJyZWFzb24iOiJIYW5nIGdpYSJ9', DATEADD(DAY, -3, @Now)),
(1, N'RESOLVE_DISPUTE',N'Dispute', 1,  N'127.0.0.1', N'SAMPLE_BASE64_ENC:eyJkaXNwdXRlSWQiOjEsImFtb3VudFJlZnVuZGVkIjozNDkuMDB9', DATEADD(DAY, -9, @Now));
GO

PRINT N'>>> Khoi tao CloneEbayDB + Bang mo rong Admin + Du lieu mau THANH CONG!';
GO
