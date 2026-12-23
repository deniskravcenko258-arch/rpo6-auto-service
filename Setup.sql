/*
  ГАРАЖ — схема базы данных автосервиса
  SQL Server 2019+

  Скрипт создаёт новую БД AutoServiceDB и тестовые данные.
  Запускайте целиком в SQL Server Management Studio (SSMS).
*/

USE master;
GO

IF DB_ID(N'AutoServiceDB') IS NULL
    CREATE DATABASE AutoServiceDB;
GO

USE AutoServiceDB;
GO

/* Клиенты и учётные записи */
IF OBJECT_ID(N'dbo.Customers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Customers
    (
        Id          INT IDENTITY(1,1) CONSTRAINT PK_Customers PRIMARY KEY,
        Login       NVARCHAR(100) NOT NULL,
        [Password]  NVARCHAR(255) NOT NULL,
        FullName    NVARCHAR(200) NOT NULL,
        Phone       NVARCHAR(30) NULL,
        Email       NVARCHAR(254) NULL,
        [Role]      NVARCHAR(20) NOT NULL CONSTRAINT DF_Customers_Role DEFAULT N'customer',
        CreatedAt   DATETIME2(0) NOT NULL CONSTRAINT DF_Customers_CreatedAt DEFAULT SYSDATETIME(),
        IsActive    BIT NOT NULL CONSTRAINT DF_Customers_IsActive DEFAULT 1,
        CONSTRAINT UQ_Customers_Login UNIQUE (Login),
        CONSTRAINT CK_Customers_Role CHECK ([Role] IN (N'customer', N'manager', N'admin'))
    );
END;
GO

/* Автомобили клиентов */
IF OBJECT_ID(N'dbo.Vehicles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Vehicles
    (
        Id              INT IDENTITY(1,1) CONSTRAINT PK_Vehicles PRIMARY KEY,
        CustomerId      INT NOT NULL,
        Make            NVARCHAR(80) NOT NULL,
        Model           NVARCHAR(100) NOT NULL,
        Year            SMALLINT NULL,
        RegistrationNo  NVARCHAR(20) NOT NULL,
        VIN             CHAR(17) NULL,
        CreatedAt       DATETIME2(0) NOT NULL CONSTRAINT DF_Vehicles_CreatedAt DEFAULT SYSDATETIME(),
        CONSTRAINT FK_Vehicles_Customers FOREIGN KEY (CustomerId) REFERENCES dbo.Customers(Id),
        CONSTRAINT UQ_Vehicles_RegistrationNo UNIQUE (RegistrationNo),
        CONSTRAINT CK_Vehicles_Year CHECK (Year IS NULL OR Year BETWEEN 1900 AND 2100),
        CONSTRAINT CK_Vehicles_VIN CHECK (VIN IS NULL OR LEN(VIN) = 17)
    );
END;
GO

/* Каталог услуг автосервиса */
IF OBJECT_ID(N'dbo.Services', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Services
    (
        Id              INT IDENTITY(1,1) CONSTRAINT PK_Services PRIMARY KEY,
        Name            NVARCHAR(200) NOT NULL,
        Category        NVARCHAR(100) NOT NULL,
        Description     NVARCHAR(1000) NULL,
        DurationMinutes INT NOT NULL,
        Price           DECIMAL(10,2) NOT NULL,
        IsActive        BIT NOT NULL CONSTRAINT DF_Services_IsActive DEFAULT 1,
        CreatedAt       DATETIME2(0) NOT NULL CONSTRAINT DF_Services_CreatedAt DEFAULT SYSDATETIME(),
        CONSTRAINT CK_Services_Duration CHECK (DurationMinutes BETWEEN 1 AND 1440),
        CONSTRAINT CK_Services_Price CHECK (Price >= 0)
    );
END;
GO

/* Рабочие посты */
IF OBJECT_ID(N'dbo.WorkBays', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WorkBays
    (
        Id          INT IDENTITY(1,1) CONSTRAINT PK_WorkBays PRIMARY KEY,
        Name        NVARCHAR(100) NOT NULL,
        Description NVARCHAR(300) NULL,
        IsActive    BIT NOT NULL CONSTRAINT DF_WorkBays_IsActive DEFAULT 1,
        CONSTRAINT UQ_WorkBays_Name UNIQUE (Name)
    );
END;
GO

/* Запись клиента на обслуживание */
IF OBJECT_ID(N'dbo.Appointments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Appointments
    (
        Id          INT IDENTITY(1,1) CONSTRAINT PK_Appointments PRIMARY KEY,
        CustomerId  INT NOT NULL,
        VehicleId   INT NOT NULL,
        ServiceId   INT NOT NULL,
        WorkBayId   INT NOT NULL,
        StartTime   DATETIME2(0) NOT NULL,
        EndTime     DATETIME2(0) NOT NULL,
        Status      NVARCHAR(20) NOT NULL CONSTRAINT DF_Appointments_Status DEFAULT N'Новая',
        Notes       NVARCHAR(1000) NULL,
        CreatedAt   DATETIME2(0) NOT NULL CONSTRAINT DF_Appointments_CreatedAt DEFAULT SYSDATETIME(),
        CONSTRAINT FK_Appointments_Customers FOREIGN KEY (CustomerId) REFERENCES dbo.Customers(Id),
        CONSTRAINT FK_Appointments_Vehicles FOREIGN KEY (VehicleId) REFERENCES dbo.Vehicles(Id),
        CONSTRAINT FK_Appointments_Services FOREIGN KEY (ServiceId) REFERENCES dbo.Services(Id),
        CONSTRAINT FK_Appointments_WorkBays FOREIGN KEY (WorkBayId) REFERENCES dbo.WorkBays(Id),
        CONSTRAINT CK_Appointments_Time CHECK (EndTime > StartTime),
        CONSTRAINT CK_Appointments_Status CHECK (Status IN (N'Новая', N'Подтверждена', N'В работе', N'Выполнена', N'Отменена'))
    );
END;
GO

CREATE INDEX IX_Appointments_Customer_StartTime
    ON dbo.Appointments(CustomerId, StartTime DESC);
GO

CREATE INDEX IX_Appointments_Bay_StartTime
    ON dbo.Appointments(WorkBayId, StartTime)
    INCLUDE (EndTime, Status);
GO

/* Заказы на ремонт/обслуживание */
IF OBJECT_ID(N'dbo.Orders', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Orders
    (
        Id              INT IDENTITY(1,1) CONSTRAINT PK_Orders PRIMARY KEY,
        CustomerId      INT NOT NULL,
        VehicleId       INT NOT NULL,
        AppointmentId   INT NULL,
        Status          NVARCHAR(20) NOT NULL CONSTRAINT DF_Orders_Status DEFAULT N'Новый',
        CreatedAt       DATETIME2(0) NOT NULL CONSTRAINT DF_Orders_CreatedAt DEFAULT SYSDATETIME(),
        CompletedAt     DATETIME2(0) NULL,
        ManagerComment  NVARCHAR(1000) NULL,
        CONSTRAINT FK_Orders_Customers FOREIGN KEY (CustomerId) REFERENCES dbo.Customers(Id),
        CONSTRAINT FK_Orders_Vehicles FOREIGN KEY (VehicleId) REFERENCES dbo.Vehicles(Id),
        CONSTRAINT FK_Orders_Appointments FOREIGN KEY (AppointmentId) REFERENCES dbo.Appointments(Id),
        CONSTRAINT UQ_Orders_Appointment UNIQUE (AppointmentId),
        CONSTRAINT CK_Orders_Status CHECK (Status IN (N'Новый', N'В работе', N'Выполнен', N'Отменён'))
    );
END;
GO

/* Услуги и стоимость, зафиксированные в заказе */
IF OBJECT_ID(N'dbo.OrderItems', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OrderItems
    (
        Id              INT IDENTITY(1,1) CONSTRAINT PK_OrderItems PRIMARY KEY,
        OrderId         INT NOT NULL,
        ServiceId       INT NOT NULL,
        ServiceName     NVARCHAR(200) NOT NULL,
        Quantity        INT NOT NULL CONSTRAINT DF_OrderItems_Quantity DEFAULT 1,
        UnitPrice       DECIMAL(10,2) NOT NULL,
        CONSTRAINT FK_OrderItems_Orders FOREIGN KEY (OrderId) REFERENCES dbo.Orders(Id) ON DELETE CASCADE,
        CONSTRAINT FK_OrderItems_Services FOREIGN KEY (ServiceId) REFERENCES dbo.Services(Id),
        CONSTRAINT CK_OrderItems_Quantity CHECK (Quantity > 0),
        CONSTRAINT CK_OrderItems_UnitPrice CHECK (UnitPrice >= 0)
    );
END;
GO

/* Корзина записи: услуги, автомобиль, время и пост */
IF OBJECT_ID(N'dbo.CartItems', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CartItems
    (
        Id          INT IDENTITY(1,1) CONSTRAINT PK_CartItems PRIMARY KEY,
        CustomerId  INT NOT NULL,
        VehicleId   INT NOT NULL,
        ServiceId   INT NOT NULL,
        WorkBayId   INT NOT NULL,
        StartTime   DATETIME2(0) NOT NULL,
        AddedAt     DATETIME2(0) NOT NULL CONSTRAINT DF_CartItems_AddedAt DEFAULT SYSDATETIME(),
        CONSTRAINT FK_CartItems_Customers FOREIGN KEY (CustomerId) REFERENCES dbo.Customers(Id) ON DELETE CASCADE,
        CONSTRAINT FK_CartItems_Vehicles FOREIGN KEY (VehicleId) REFERENCES dbo.Vehicles(Id),
        CONSTRAINT FK_CartItems_Services FOREIGN KEY (ServiceId) REFERENCES dbo.Services(Id),
        CONSTRAINT FK_CartItems_WorkBays FOREIGN KEY (WorkBayId) REFERENCES dbo.WorkBays(Id),
        CONSTRAINT UQ_CartItems_Customer_Slot UNIQUE (CustomerId, WorkBayId, StartTime)
    );
END;
GO

/* Тестовые учётные записи (для учебного запуска; замените пароли перед публикацией) */
IF NOT EXISTS (SELECT 1 FROM dbo.Customers WHERE Login = N'admin')
    INSERT dbo.Customers(Login, [Password], FullName, Phone, [Role])
    VALUES (N'admin', N'admin123', N'Администратор автосервиса', N'+7 900 000-00-01', N'admin');

IF NOT EXISTS (SELECT 1 FROM dbo.Customers WHERE Login = N'manager')
    INSERT dbo.Customers(Login, [Password], FullName, Phone, [Role])
    VALUES (N'manager', N'manager123', N'Менеджер сервиса', N'+7 900 000-00-02', N'manager');

IF NOT EXISTS (SELECT 1 FROM dbo.Customers WHERE Login = N'client')
    INSERT dbo.Customers(Login, [Password], FullName, Phone, [Role])
    VALUES (N'client', N'client123', N'Иван Петров', N'+7 900 000-00-03', N'customer');
GO

/* Тестовый автомобиль */
IF NOT EXISTS (SELECT 1 FROM dbo.Vehicles WHERE RegistrationNo = N'А123ВС777')
BEGIN
    INSERT dbo.Vehicles(CustomerId, Make, Model, Year, RegistrationNo, VIN)
    SELECT Id, N'Toyota', N'Camry', 2020, N'А123ВС777', N'JTNB11HK303000001'
    FROM dbo.Customers WHERE Login = N'client';
END;
GO

/* Тестовые услуги */
IF NOT EXISTS (SELECT 1 FROM dbo.Services WHERE Name = N'Замена моторного масла')
    INSERT dbo.Services(Name, Category, Description, DurationMinutes, Price)
    VALUES
      (N'Замена моторного масла', N'ТО', N'Замена масла и масляного фильтра', 45, 3500),
      (N'Компьютерная диагностика', N'Диагностика', N'Считывание ошибок и проверка систем автомобиля', 60, 2500),
      (N'Шиномонтаж R16', N'Шины и диски', N'Снятие, установка и балансировка четырёх колёс', 60, 4000),
      (N'Замена тормозных колодок', N'Ремонт', N'Замена передних или задних тормозных колодок', 90, 5000),
      (N'Плановое ТО', N'ТО', N'Комплексная проверка основных узлов автомобиля', 120, 7500);
GO

/* Тестовые посты */
IF NOT EXISTS (SELECT 1 FROM dbo.WorkBays WHERE Name = N'Пост 1')
    INSERT dbo.WorkBays(Name, Description)
    VALUES (N'Пост 1', N'Общий ремонт и обслуживание'),
           (N'Пост 2', N'Диагностика и техническое обслуживание'),
           (N'Пост 3', N'Шиномонтаж');
GO