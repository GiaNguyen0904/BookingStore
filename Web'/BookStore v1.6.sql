use master
go
CREATE DATABASE BookStore
ON (FILENAME = 'D:\DATA_BookStore\BookStore.mdf'),
   (FILENAME = 'D:\DATA_BookStore\BookStore_log.ldf')
FOR ATTACH;

drop database [BookStore]

CREATE DATABASE [BookStore] ON PRIMARY 
	( NAME = 'BookStore', 
	FILENAME = 'D:\DATA_BookStore\BookStore.mdf' , 
	SIZE = 8MB ,
	MAXSIZE = UNLIMITED, 
	FILEGROWTH = 10% )
 LOG ON 
	( NAME = 'BookStore_log', 
	FILENAME = 'D:\DATA_BookStore\BookStore_log.ldf' , 
	SIZE = 8MB , 
	MAXSIZE = 1024MB, 
	FILEGROWTH = 10%)

use [BookStore]

go
create schema [Store];
go
create schema [OrderSystem];
go
create schema [Shipment];
go
create schema [Report];

--========================================================================================================================table
--- Thêm cột Balance cho bảng AspNetUser
ALTER TABLE dbo.AspNetUsers
ADD Balance DECIMAL(18,2) NOT NULL DEFAULT 0;
-- category table
go
create table [Store].[Category] (
    CategoryID int identity(1,1),
	IsActive BIT NOT NULL DEFAULT 1,
    CategoryName NVARCHAR(100) NOT NULL,
	constraint pk_Store_Category primary key (CategoryID)
);
go
-- discount table
create table [Store].[Discount] (
    DiscountID int identity(1,1),
    DiscountName nvarchar(100),
    DiscountPercentage decimal(5,2) check (DiscountPercentage BETWEEN 0 AND 100),
	constraint pk_Store_Discount primary key (DiscountID)
);	
-- book table
go
create table [Store].[Book](
	BookID int identity(1,1) not null,
	IsActive BIT NOT NULL DEFAULT 1,
	BookName nvarchar(100) not null,
	BookDesc nvarchar(200) not null,
	CategoryID int not null,
	Author nvarchar(50) not null,
	Translator nvarchar(50) null,
	Publisher nvarchar(50) not null,
	PublishDate date not null,
	BookCover NVARCHAR(255) NULL,
	AltText NVARCHAR(100) not NULL,
	Pages int not null check (Pages > 0),
	UnitPrice decimal(10,2) NOT NULL check (UnitPrice > 0),
	DiscountID int null,
	Stock int default 0 check (Stock >= 0),
	ReorderQuantity INT NOT NULL CHECK (ReorderQuantity > 0),
    ReorderLevel INT NOT NULL CHECK (ReorderLevel > 0),
	constraint pk_Store_Book primary key (BookID),
	constraint fk_Store_CategoryID foreign key (CategoryID) references [Store].[Category](CategoryID),
	constraint fk_Store_DiscountID foreign key (DiscountID) references [Store].[Discount](DiscountID)
)
go
-- cart table

create table [OrderSystem].[Cart](
    CartID INT IDENTITY(1,1) PRIMARY KEY,
	IsActive BIT NOT NULL DEFAULT 1,
	AspNetUserId nvarchar(450) NULL,
	CartDate date not null,
	TotalPrice DECIMAL(10,2) DEFAULT 0 not null,
    IsAnonymous BIT NOT NULL DEFAULT 1,
	constraint fk_Account_User foreign key (AspNetUserId) references dbo.AspNetUsers(Id);
)
--cartItem table
go
create table [OrderSystem].[CartItem](
	CartItemID int identity(1,1) not null,
	IsActive BIT NOT NULL DEFAULT 1,
    CartID INT NOT NULL,
	Amount int not null check (Amount > 0),
	BookID int not null,
	UnitPrice DECIMAL(10,2) NULL,
	SubTotal AS (Amount * UnitPrice) persisted NOT NULL,
	constraint pk_OderSystem_CartItemID primary key (CartItemID),
    constraint fk_OrderSystem_CartID foreign key (CartID) references [OrderSystem].[Cart](CartID)
)
--ship table
go
create table [Shipment].[ShipmentMethod](
	ShipmentMethodID int identity(1,1) not null ,
	IsActive BIT NOT NULL DEFAULT 1,
	MethodName nvarchar(100)
	constraint pk_Shipment_ShipmentMethod primary key (ShipmentMethodID)
)
-- order table
go
create table [OrderSystem].[Order](
	OrderID int identity (1,1) not null,
	IsActive BIT NOT NULL DEFAULT 1,
	CartID int not null,
	ShipmentMethodID int not null,
	OrderDate date not null,
	ConfirmDate DATETIME NULL,
	OrderStatus NVARCHAR(20) DEFAULT 'Pending' CHECK (OrderStatus IN ('Pending', 'Confirmed', 'Cancelled')),
	constraint pk_OrderSystem_Order primary key (OrderID),
    constraint fk_OrderSystem_CartID_Order foreign key (CartID) references [OrderSystem].[Cart](CartID),
	constraint fk_Shipment_ShipmentID foreign key (ShipmentMethodID) references [Shipment].[ShipmentMethod](ShipmentMethodID)
)
-- revenue table
go
CREATE TABLE [Report].[Revenue](
    RevenueID INT IDENTITY(1,1),
    TotalRevenue DECIMAL(10,2) DEFAULT 0,
    TotalBooksSold INT DEFAULT 0,
    GeneratedDate DATETIME DEFAULT GETDATE()
	constraint pk_Report_Revenue primary key (RevenueID)
);
-- book-sales table
GO
CREATE TABLE [Report].[BookSales] (
    BookSalesID INT IDENTITY(1,1),
    BookID INT NOT NULL,
    QuantitySold INT DEFAULT 0 CHECK (QuantitySold >= 0),
    TotalRevenue DECIMAL(18,2) DEFAULT 0 CHECK (TotalRevenue >= 0),
	constraint pk_Report_BookSales primary key (BookSalesID),
    CONSTRAINT fk_Report_Book FOREIGN KEY (BookID) REFERENCES [Store].[Book](BookID),
    CONSTRAINT uq_Report_Book UNIQUE (BookID)
);
--======================================================================================================================== trigger
GO
CREATE OR ALTER TRIGGER [OrderSystem].[tr_CartItem_SyncPrice]
ON [OrderSystem].[CartItem]
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    -- Update UnitPrice from Book whenever:
    -- 1. Row is inserted
    -- 2. BookID is changed
    -- 3. Admin manually edits UnitPrice (we override it)

    UPDATE ci
    SET ci.UnitPrice = b.UnitPrice
    FROM [OrderSystem].[CartItem] ci
    JOIN inserted i ON ci.CartItemID = i.CartItemID
    JOIN [Store].[Book] b ON i.BookID = b.BookID;
END;
GO

GO
CREATE OR ALTER TRIGGER [OrderSystem].[tr_CartItem_Insert]
ON [OrderSystem].[CartItem]
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @NewItems TABLE
    (
        CartItemID INT,
        CartID INT,
        BookID INT,
        Amount INT,
        UnitPrice DECIMAL(10,2)
    );

    -- Stage inserted rows along with authoritative UnitPrice from Book
    INSERT INTO @NewItems (CartItemID, CartID, BookID, Amount, UnitPrice)
    SELECT i.CartItemID, i.CartID, i.BookID, i.Amount, b.UnitPrice
    FROM inserted i
    JOIN [Store].[Book] b ON i.BookID = b.BookID;

    -- Determine affected users (from the Cart referenced by the inserted rows)
    ;WITH InsertedUsers AS (
        SELECT DISTINCT c.AspNetUserId
        FROM @NewItems ni
        JOIN [OrderSystem].[Cart] c ON ni.CartID = c.CartID
    )
    INSERT INTO [OrderSystem].[Cart] (AspNetUserId, CartDate, IsActive)
    SELECT iu.AspNetUserId, GETDATE(), 1
    FROM InsertedUsers iu
    WHERE NOT EXISTS (
        SELECT 1
        FROM [OrderSystem].[Cart] ac
        WHERE ac.AspNetUserId = iu.AspNetUserId AND ac.IsActive = 1
    );

    -- Map original CartID to the user's active CartID
    DECLARE @ActiveCartMap TABLE
    (
        OrigCartID INT,
        UserID NVARCHAR(450),
        ActiveCartID INT
    );

    INSERT INTO @ActiveCartMap (OrigCartID, UserID, ActiveCartID)
    SELECT DISTINCT
        c.CartID,
        c.AspNetUserId,
        ac.CartID
    FROM [OrderSystem].[Cart] c
    JOIN @NewItems ni ON ni.CartID = c.CartID
    JOIN [OrderSystem].[Cart] ac
        ON ac.AspNetUserId = c.AspNetUserId
        AND ac.IsActive = 1;

    -- Reassign staged rows to active cart IDs
    UPDATE ni
    SET ni.CartID = m.ActiveCartID
    FROM @NewItems ni
    JOIN @ActiveCartMap m
        ON ni.CartID = m.OrigCartID;

    -- Remove the transient rows that were inserted by the original INSERT (we will upsert from @NewItems)
    DELETE ci
    FROM [OrderSystem].[CartItem] ci
    JOIN @NewItems ni
        ON ci.CartItemID = ni.CartItemID;

    -- Consolidate staged rows by CartID/BookID (sum amounts)
    ;WITH Src AS (
        SELECT
            CartID,
            BookID,
            SUM(Amount) AS Amount,
            MAX(UnitPrice) AS UnitPrice
        FROM @NewItems
        GROUP BY CartID, BookID
    )
    MERGE INTO [OrderSystem].[CartItem] AS T
    USING Src AS S
        ON T.CartID = S.CartID
       AND T.BookID = S.BookID
    WHEN MATCHED THEN
        UPDATE SET
            T.Amount = T.Amount + S.Amount,
            T.IsActive = 1
    WHEN NOT MATCHED THEN
        INSERT (CartID, BookID, Amount, UnitPrice, IsActive)
        VALUES (S.CartID, S.BookID, S.Amount, S.UnitPrice, 1);
END;

GO

GO
CREATE OR ALTER TRIGGER [OrderSystem].[tr_UpdateCartTotal_OnCartItem]
ON [OrderSystem].[CartItem]
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH ChangedCarts AS (
        SELECT CartID FROM inserted
        UNION
        SELECT CartID FROM deleted
    )
    UPDATE c
    SET c.TotalPrice = ISNULL((
        SELECT SUM(ci.SubTotal)
        FROM [OrderSystem].[CartItem] ci
        WHERE ci.CartID = c.CartID
    ), 0.00) -- coalesce NULL -> 0.00
    FROM [OrderSystem].[Cart] c
    JOIN ChangedCarts cc ON c.CartID = cc.CartID;
END;
GO

GO
CREATE OR ALTER TRIGGER [Store].[tr_InitBookSales]
ON [Store].[Book]
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;

    -- Insert a blank BookSales row for each new book
    INSERT INTO [Report].[BookSales] (BookID, QuantitySold, TotalRevenue)
    SELECT 
        i.BookID,
        0 AS QuantitySold,
        0 AS TotalRevenue
    FROM inserted i;
END;
GO

--======================================================================================================================== procedure
GO
CREATE OR ALTER PROCEDURE [OrderSystem].[ConfirmOrder]
    @OrderID INT
AS
BEGIN
    SET NOCOUNT ON;

        -- 1 Check if order exists and is still pending
    IF EXISTS (SELECT 1 FROM [OrderSystem].[Order] WHERE OrderID = @OrderID AND OrderStatus = 'Pending')
    BEGIN
		-- get CartID to insert report
		DECLARE @CartID INT;
		SELECT @CartID = CartID FROM [OrderSystem].[Order] WHERE OrderID = @OrderID;

        -- 2 Reduce stock for all books in the order
        UPDATE b
        SET b.Stock = b.Stock - ci.Amount
        FROM [Store].[Book] b
        JOIN [OrderSystem].[CartItem] ci ON ci.BookID = b.BookID
        JOIN [OrderSystem].[Order] o ON o.CartID = ci.CartID
        WHERE o.OrderID = @OrderID;

        -- 3 Change status to Confirmed
        UPDATE [OrderSystem].[Order]
        SET OrderStatus = 'Confirmed',
			ConfirmDate = GETDATE()
        WHERE OrderID = @OrderID;

		-- 4 Update Revenue table
        INSERT INTO [Report].[Revenue] ( TotalBooksSold, TotalRevenue)
        SELECT 
            SUM(ci.Amount),
            MAX(c.TotalPrice)
        FROM [OrderSystem].[Cart] c
		JOIN [OrderSystem].[CartItem] ci ON ci.CartID = c.CartID
		WHERE c.CartID = @CartID;

		-- 5️ Update BookSales table
		MERGE [Report].[BookSales] AS bs
		USING (
			SELECT 
				ci.BookID,
				SUM(ci.Amount) AS SoldQty,
				SUM(ci.SubTotal) AS SoldRevenue
			FROM [OrderSystem].[CartItem] ci
			WHERE ci.CartID = @CartID
			GROUP BY ci.BookID
		) AS src
		ON bs.BookID = src.BookID
		WHEN MATCHED THEN
			UPDATE SET 
				bs.QuantitySold = bs.QuantitySold + src.SoldQty,
				bs.TotalRevenue = bs.TotalRevenue + src.SoldRevenue
		WHEN NOT MATCHED THEN
			INSERT (BookID, QuantitySold, TotalRevenue)
			VALUES (src.BookID, src.SoldQty, src.SoldRevenue);

		-- 6 Mark the cart as inactive
		UPDATE [OrderSystem].[Cart]
		SET IsActive = 0
		WHERE CartID = @CartID;
    END
    ELSE
    BEGIN
        RAISERROR('Order cannot be confirmed (already confirmed or cancelled).', 16, 1);
    END
END;
GO

CREATE OR ALTER PROCEDURE [OrderSystem].[CancelOrder]
    @OrderID INT
AS
BEGIN
    SET NOCOUNT ON;

    -- Attempt to cancel only pending orders
    UPDATE [OrderSystem].[Order]
    SET OrderStatus = 'Cancelled'
    WHERE OrderID = @OrderID AND OrderStatus = 'Pending';

	-- Mark the cart inactive
	UPDATE [OrderSystem].[Cart]
	SET IsActive = 0
	WHERE CartID = (SELECT CartID FROM [OrderSystem].[Order] WHERE OrderID = @OrderID);

    -- Check if no rows were updated
    IF @@ROWCOUNT = 0
    BEGIN
        RAISERROR('Order cannot be cancelled (already confirmed or cancelled).', 16, 1);
    END
END;
GO

--======================================================================================================================== insert
-- Store.Category
go
INSERT INTO [Store].[Category] (CategoryName)
VALUES
    (N'Fiction'),
    (N'Science'),
    (N'History'),
    (N'Children'),
    (N'Mystery');
SELECT * FROM [Store].[Category];
-- Store.Discount
go
INSERT INTO [Store].[Discount] (DiscountName, DiscountPercentage)
VALUES
('No Discount',     0),
('Summer Sale',     10),
('Member Discount', 15),
('Holiday Special', 20),
('Clearance',       25);
SELECT * FROM [Store].[Discount];
-- Store.Book
go
INSERT INTO [Store].[Book]
(BookName, BookDesc, CategoryID, Author, Translator, Publisher, PublishDate, BookCover, AltText, Pages, UnitPrice, DiscountID, Stock, ReorderQuantity, ReorderLevel)
VALUES
-- ===================== Fiction (1) =====================
('To Kill a Mockingbird','Classic novel about racial injustice',1,'Harper Lee',NULL,'J.B. Lippincott & Co.','1960-07-11',
'/images/Books/to-kill-a-mockingbird.jpg','To Kill a Mockingbird book cover',281,12.99,NULL,10,5,2),

('Gone with the Wind','Historical fiction set in American Civil War',1,'Margaret Mitchell',NULL,'Macmillan','1936-06-30',
'/images/Books/gone-with-the-wind.jpg','Gone with the Wind book cover',1037,18.50,NULL,8,5,2),

('Riddley Walker','Post-apocalyptic novel',1,'Russell Hoban',NULL,'Jonathan Cape','1980-10-16',
'/images/Books/riddley-walker.jpg','Riddley Walker book cover',212,15.00,NULL,5,5,2),

('The Hobbit','Fantasy adventure novel',1,'J.R.R. Tolkien',NULL,'George Allen & Unwin','1937-09-21',
'/images/Books/the-hobbit.jpg','The Hobbit book cover',310,14.99,NULL,12,5,2),

('The Case of the Missing Marquess','First Enola Holmes mystery',1,'Nancy Springer',NULL,'Penguin Young Readers','2006-05-01',
'/images/Books/the-case-of-the-missing-marquess.jpg','The Case of the Missing Marquess book cover',240,10.99,NULL,7,5,2),

-- ===================== Science (2) =====================
('A Short History of Nearly Everything','Popular science overview',2,'Bill Bryson',NULL,'Broadway Books','2003-05-06',
'/images/Books/a-short-history-of-nearly-everything.jpg','A Short History of Nearly Everything book cover',544,17.95,NULL,6,5,2),

('A Brief History of Time','Cosmology explained',2,'Stephen W. Hawking',NULL,'Bantam Books','1988-04-01',
'/images/Books/a-brief-history-of-time.jpg','A Brief History of Time book cover',212,15.00,NULL,8,5,2),

('Cosmos','Science exploration by Carl Sagan',2,'Carl Sagan',NULL,'Random House','1980-09-01',
'/images/Books/cosmos.jpg','Cosmos book cover',384,18.99,NULL,5,5,2),

('Understanding Physics','Introductory physics',2,'Isaac Asimov',NULL,'Walker and Company','1966-01-01',
'/images/Books/understanding-physics.jpg','Understanding Physics book cover',832,25.00,NULL,4,5,2),

('Physics of the Impossible','Speculative physics explained',2,'Michio Kaku',NULL,'Doubleday Publishing','2008-01-01',
'/images/Books/physics-of-the-impossible.jpg','Physics of the Impossible book cover',288,16.99,NULL,6,5,2),

-- ===================== History (3) =====================
('Guns, Germs, and Steel','History of societies',3,'Jared Diamond',NULL,'W.W. Norton & Company','1997-03-01',
'/images/Books/guns-germs-and-steel.jpg','Guns Germs and Steel book cover',480,20.00,NULL,5,5,2),

('The Silk Roads','New history of world',3,'Peter Frankopan',NULL,'Bloomsbury','2015-08-27',
'/images/Books/the-silk-roads.jpg','The Silk Roads book cover',656,22.00,NULL,4,5,2),

('A People''s History of the United States','Alternative US history',3,'Howard Zinn',NULL,'Harper Perennial','1980-10-01',
'/images/Books/a-peoples-history-of-the-united-states.jpg','A Peoples History of the United States book cover',752,19.99,NULL,3,5,2),

('An Army at Dawn','The Allied invasion of North Africa in World War II',3,'Rick Atkinson',NULL,'Henry Holt & Co.','2002-05-14',
'/images/Books/an-army-at-dawn.jpg','An Army at Dawn book cover',640,32.00,NULL,2,5,2),

('The Wright Brothers','Aviation history',3,'David McCullough',NULL,'Simon & Schuster','2015-05-05',
'/images/Books/the-wright-brothers.jpg','The Wright Brothers book cover',336,18.00,NULL,5,5,2),

-- ===================== Children (4) =====================
('A Wrinkle in Time','Science fantasy novel for children',4,'Madeleine L''Engle',NULL,'Farrar, Straus and Giroux','1962-01-01',
'/images/Books/a-wrinkle-in-time.jpg','A Wrinkle in Time book cover',256,12.50,NULL,9,5,2),

('Dinosaurs Before Dark','Magic Tree House #1',4,'Mary Pope Osborne',NULL,'Random House','1992-01-01',
'/images/Books/dinosaurs-before-dark.jpg','Dinosaurs Before Dark book cover',80,8.99,NULL,10,5,2),

('Over Sea, Under Stone','Children''s fantasy adventure',4,'Susan Cooper',NULL,'Jonathan Cape','1965-05-01',
'/images/Books/over-sea-under-stone.jpg','Over Sea Under Stone book cover',252,11.99,NULL,6,5,2),

('The Last Mapmaker','Children''s adventure novel',4,'Christina Soontornvat',NULL,'Candlewick Press','2021-04-12',
'/images/Books/the-last-mapmaker.jpg','The Last Mapmaker book cover',368,14.99,NULL,7,5,2),

('Alice''s Adventures in Wonderland','Classic children''s fantasy novel',4,'Lewis Carroll',NULL,'Macmillan','1865-11-26',
'/images/Books/alices-adventures-in-wonderland.jpg','Alices Adventures in Wonderland book cover',192,11.99,NULL,7,5,2),

-- ===================== Mystery (5) =====================
('The Da Vinci Code','Mystery thriller',5,'Dan Brown',NULL,'Doubleday','2003-03-18',
'/images/Books/the-da-vinci-code.jpg','The Da Vinci Code book cover',489,16.99,NULL,9,5,2),

('The Secret of Terror Castle','Three Investigators mystery',5,'Robert Arthur Jr.',NULL,'Random House','1964-01-01',
'/images/Books/the-secret-of-terror-castle.jpg','The Secret of Terror Castle book cover',192,9.99,NULL,6,5,2),

('The Mystery of the Burnt Cottage','Five Find-Outers mystery',5,'Enid Blyton',NULL,'George Newnes Ltd','1943-01-01',
'/images/Books/the-mystery-of-the-burnt-cottage.jpg','The Mystery of the Burnt Cottage book cover',192,9.50,NULL,8,5,2),

('The Case of the Left-Handed Lady','Enola Holmes mystery',5,'Nancy Springer',NULL,'Penguin Young Readers','2007-01-01',
'/images/Books/the-case-of-the-left-handed-lady.jpg','The Case of the Left-Handed Lady book cover',240,10.99,NULL,7,5,2),

('And Then There Were None','Classic crime mystery',5,'Agatha Christie',NULL,'Collins Crime Club','1939-11-06',
'/images/Books/and-then-there-were-none.jpg','And Then There Were None book cover',272,14.99,NULL,5,5,2);
--update description
-- ===================== Fiction (1) =====================
UPDATE [Store].[Book] SET BookDesc = N'A deeply moving classic novel about racial injustice, childhood innocence, and moral growth, as seen through the eyes of Scout Finch in the American South.' WHERE BookID = 1;

UPDATE [Store].[Book] SET BookDesc = N'A sweeping historical fiction set against the backdrop of the American Civil War, exploring love, loss, and the enduring human spirit through Scarlett O''Hara''s life.' WHERE BookID = 2;

UPDATE [Store].[Book] SET BookDesc = N'A haunting post-apocalyptic tale exploring language, society, and the human capacity for resilience and survival in a devastated future.' WHERE BookID = 3;

UPDATE [Store].[Book] SET BookDesc = N'A timeless fantasy adventure chronicling the journey of Bilbo Baggins through Middle-earth, filled with magic, danger, and unexpected heroism.' WHERE BookID = 4;

UPDATE [Store].[Book] SET BookDesc = N'The first thrilling mystery in the Enola Holmes series, following Sherlock Holmes'' younger sister as she solves her first puzzling case with intelligence and courage.' WHERE BookID = 5;

-- ===================== Science (2) =====================
UPDATE [Store].[Book] SET BookDesc = N'A fascinating overview of scientific discovery and human understanding, covering everything from the Big Bang to the rise of civilization in an engaging, accessible style.' WHERE BookID = 6;

UPDATE [Store].[Book] SET BookDesc = N'Stephen Hawking''s landmark work explaining the mysteries of the universe, black holes, and the nature of time in a way that captivates both scientists and general readers.' WHERE BookID = 7;

UPDATE [Store].[Book] SET BookDesc = N'Carl Sagan''s iconic exploration of the cosmos, blending astronomy, philosophy, and the wonder of science to reveal the universe in all its beauty.' WHERE BookID = 8;

UPDATE [Store].[Book] SET BookDesc = N'An introductory guide to physics covering mechanics, thermodynamics, and electromagnetism, aimed at curious minds seeking to understand the principles of the physical world.' WHERE BookID = 9;

UPDATE [Store].[Book] SET BookDesc = N'Michio Kaku explores the boundaries of physics, from wormholes to time travel, providing an imaginative yet scientifically grounded look at what is theoretically possible.' WHERE BookID = 10;

-- ===================== History (3) =====================
UPDATE [Store].[Book] SET BookDesc = N'Jared Diamond''s award-winning exploration of how geography, environment, and technology shaped the fate of civilizations throughout history.' WHERE BookID = 11;

UPDATE [Store].[Book] SET BookDesc = N'A modern reinterpretation of world history, connecting the Silk Roads to the rise and fall of empires and the global interconnections that shaped humanity.' WHERE BookID = 12;

UPDATE [Store].[Book] SET BookDesc = N'Howard Zinn presents an alternative perspective on American history, focusing on the experiences of everyday people rather than elites, highlighting struggles for justice and equality.' WHERE BookID = 13;

UPDATE [Store].[Book] SET BookDesc = N'Rick Atkinson''s detailed account of the Allied invasion of North Africa during World War II, examining military strategy, human courage, and the complexities of war.' WHERE BookID = 14;

UPDATE [Store].[Book] SET BookDesc = N'David McCullough recounts the lives of the Wright brothers, detailing their invention of powered flight and its transformative impact on the modern world.' WHERE BookID = 15;

-- ===================== Children (4) =====================
UPDATE [Store].[Book] SET BookDesc = N'Madeleine L''Engle''s science fantasy novel combining time travel, family love, and the fight between good and evil, captivating young readers with imagination and adventure.' WHERE BookID = 16;

UPDATE [Store].[Book] SET BookDesc = N'The first book in the Magic Tree House series, where siblings Jack and Annie discover a magical tree house and embark on an exciting adventure to the age of dinosaurs.' WHERE BookID = 17;

UPDATE [Store].[Book] SET BookDesc = N'Susan Cooper''s enchanting children''s fantasy adventure, the first in a series, following three siblings uncovering magical secrets in a world of mystery and intrigue.' WHERE BookID = 18;

UPDATE [Store].[Book] SET BookDesc = N'Christina Soontornvat''s thrilling children''s adventure novel, where bravery, curiosity, and discovery guide the protagonists through uncharted lands and hidden secrets.' WHERE BookID = 19;

UPDATE [Store].[Book] SET BookDesc = N'Lewis Carroll''s classic fantasy story of Alice''s adventures in Wonderland, filled with whimsical characters, logic puzzles, and a timeless exploration of imagination.' WHERE BookID = 20;

-- ===================== Mystery (5) =====================
UPDATE [Store].[Book] SET BookDesc = N'Dan Brown''s fast-paced mystery thriller weaving history, symbols, and suspense as symbologist Robert Langdon uncovers secrets hidden for centuries.' WHERE BookID = 21;

UPDATE [Store].[Book] SET BookDesc = N'A gripping mystery featuring the Three Investigators, as they solve the eerie case of Terror Castle, blending clever deduction with suspense for young readers.' WHERE BookID = 22;

UPDATE [Store].[Book] SET BookDesc = N'Enid Blyton''s Five Find-Outers series debut, where young detectives unravel the mystery of a burnt cottage using wit, observation, and teamwork.' WHERE BookID = 23;

UPDATE [Store].[Book] SET BookDesc = N'The second Enola Holmes mystery, following her cunning investigation of a crime involving a left-handed lady, highlighting intelligence, bravery, and intrigue.' WHERE BookID = 24;

UPDATE [Store].[Book] SET BookDesc = N'Agatha Christie''s classic crime novel where ten strangers are invited to an isolated island and face suspenseful twists, secrets, and unexpected deaths.' WHERE BookID = 25;
SELECT * FROM [Store].[Book];

-- Shipment.ShipmentMethod
go
INSERT INTO [Shipment].[ShipmentMethod] (MethodName)
VALUES
('Standard Delivery'),
('Express Delivery'),
('Pickup at Store'),
('International Shipping'),
('Same-Day Delivery');
SELECT * FROM [Shipment].[ShipmentMethod]
-- Report.Revenue
go
INSERT INTO [Report].[Revenue] (TotalRevenue, TotalBooksSold)
DEFAULT VALUES;
SELECT * FROM [Report].[Revenue];
-- Report.BookSales
go
INSERT INTO [Report].[BookSales] (BookID, QuantitySold, TotalRevenue)
SELECT BookID, 0, 0
FROM [Store].[Book]
WHERE BookID NOT IN (SELECT BookID FROM [Report].[BookSales]);
SELECT * FROM [Report].[BookSales];

