USE master;
GO
IF DB_ID('AutoService') IS NOT NULL DROP DATABASE AutoService;
GO
CREATE DATABASE AutoService;
GO
USE AutoService;
GO

CREATE TABLE Clients (
    Id INT IDENTITY PRIMARY KEY,
    FullName NVARCHAR(150) NOT NULL,
    Phone NVARCHAR(30) NOT NULL UNIQUE
);
CREATE TABLE Brands (
    Id INT IDENTITY PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL UNIQUE
);
CREATE TABLE Mechanics (
    Id INT IDENTITY PRIMARY KEY,
    FullName NVARCHAR(150) NOT NULL UNIQUE,
    Specialty NVARCHAR(100) NOT NULL
);
CREATE TABLE ServiceTypes (
    Id INT IDENTITY PRIMARY KEY,
    Name NVARCHAR(150) NOT NULL UNIQUE,
    BasePrice DECIMAL(10,2) NOT NULL
);
CREATE TABLE Parts (
    Id INT IDENTITY PRIMARY KEY,
    Name NVARCHAR(150) NOT NULL UNIQUE,
    Price DECIMAL(10,2) NOT NULL
);
CREATE TABLE Cars (
    Id INT IDENTITY PRIMARY KEY,
    ClientId INT NOT NULL REFERENCES Clients(Id),
    BrandId INT NOT NULL REFERENCES Brands(Id),
    Model NVARCHAR(100) NOT NULL,
    PlateNumber NVARCHAR(30) NOT NULL UNIQUE,
    Year INT NOT NULL
);
CREATE TABLE WorkOrders (
    Id INT IDENTITY PRIMARY KEY,
    ClientId INT NOT NULL REFERENCES Clients(Id),
    CarId INT NOT NULL REFERENCES Cars(Id),
    MechanicId INT NOT NULL REFERENCES Mechanics(Id),
    OrderDate DATE NOT NULL,
    Status NVARCHAR(30) NOT NULL
);
CREATE TABLE WorkOrderServices (
    Id INT IDENTITY PRIMARY KEY,
    WorkOrderId INT NOT NULL REFERENCES WorkOrders(Id),
    ServiceTypeId INT NOT NULL REFERENCES ServiceTypes(Id),
    Price DECIMAL(10,2) NOT NULL,
    Quantity INT NOT NULL
);
CREATE TABLE WorkOrderParts (
    Id INT IDENTITY PRIMARY KEY,
    WorkOrderId INT NOT NULL REFERENCES WorkOrders(Id),
    PartId INT NOT NULL REFERENCES Parts(Id),
    Price DECIMAL(10,2) NOT NULL,
    Quantity INT NOT NULL
);
CREATE TABLE ClientOrdersFlat (
    Id INT IDENTITY PRIMARY KEY,
    ClientFio NVARCHAR(150) NOT NULL,
    ClientPhone NVARCHAR(30) NOT NULL,
    CarBrand NVARCHAR(100) NOT NULL,
    CarModel NVARCHAR(100) NOT NULL,
    CarPlate NVARCHAR(30) NOT NULL,
    CarYear INT NOT NULL,
    MechanicFio NVARCHAR(150) NOT NULL,
    MechanicSpecialty NVARCHAR(100) NOT NULL,
    ServiceName NVARCHAR(150) NOT NULL,
    ServicePrice DECIMAL(10,2) NOT NULL,
    OrderDate DATE NOT NULL,
    PartName NVARCHAR(150) NOT NULL,
    PartPrice DECIMAL(10,2) NOT NULL,
    PartQty INT NOT NULL
);
GO

SET IDENTITY_INSERT Clients ON;
INSERT INTO Clients (Id, FullName, Phone) VALUES
 (1,N'Кравченко Денис Андреевич',N'+79161234567'),
 (2,N'Смирнова Анна Сергеевна',N'+79167654321'),
 (3,N'Кузнецов Валерий Александрович',N'+79165551234'),
 (4,N'Новиков Кирилл Валерьевич',N'+79163332211');
SET IDENTITY_INSERT Clients OFF;
SET IDENTITY_INSERT Brands ON;
INSERT INTO Brands (Id, Name) VALUES (1,N'Toyota'),(2,N'Kia'),(3,N'BMW'),(4,N'Hyundai');
SET IDENTITY_INSERT Brands OFF;
SET IDENTITY_INSERT Mechanics ON;
INSERT INTO Mechanics (Id, FullName, Specialty) VALUES
 (1,N'Иванов Иван Иванович',N'двигатель'),
 (2,N'Петров Пётр Петрович',N'электрика'),
 (3,N'Сидоров Сидор Сидорович',N'ходовая часть');
SET IDENTITY_INSERT Mechanics OFF;
SET IDENTITY_INSERT ServiceTypes ON;
INSERT INTO ServiceTypes (Id, Name, BasePrice) VALUES
 (1,N'замена масла',3200),(2,N'диагностика двигателя',2000),
 (3,N'замена аккумулятора',1800),(4,N'замена тормозных колодок',4200);
SET IDENTITY_INSERT ServiceTypes OFF;
SET IDENTITY_INSERT Parts ON;
INSERT INTO Parts (Id, Name, Price) VALUES
 (1,N'Масло моторное 5W-30',1200),(2,N'Свеча зажигания',900),
 (3,N'Аккумулятор 60Ah',6500),(4,N'Колодки передние',3800);
SET IDENTITY_INSERT Parts OFF;
SET IDENTITY_INSERT Cars ON;
INSERT INTO Cars (Id, ClientId, BrandId, Model, PlateNumber, Year) VALUES
 (1,1,1,N'Camry',N'А123ВС777',2018),(2,2,2,N'Rio',N'В234ОП199',2020),
 (3,3,3,N'X5',N'С345КР750',2017),(4,4,4,N'Solaris',N'Д456УК123',2019);
SET IDENTITY_INSERT Cars OFF;
SET IDENTITY_INSERT WorkOrders ON;
INSERT INTO WorkOrders (Id, ClientId, CarId, MechanicId, OrderDate, Status) VALUES
 (1,1,1,1,'2026-03-12',N'done'),(2,2,2,2,'2026-03-15',N'done'),
 (3,3,3,3,'2026-03-18',N'done'),(4,4,4,1,'2026-03-20',N'done');
SET IDENTITY_INSERT WorkOrders OFF;
SET IDENTITY_INSERT WorkOrderServices ON;
INSERT INTO WorkOrderServices (Id, WorkOrderId, ServiceTypeId, Price, Quantity) VALUES
 (1,1,1,3500,1),(2,1,2,2000,1),(3,2,3,1800,1),(4,3,4,4200,1),(5,4,1,3200,1);
SET IDENTITY_INSERT WorkOrderServices OFF;
SET IDENTITY_INSERT WorkOrderParts ON;
INSERT INTO WorkOrderParts (Id, WorkOrderId, PartId, Price, Quantity) VALUES
 (1,1,1,1200,2),(2,1,2,900,4),(3,2,3,6500,1),(4,3,4,3800,1),(5,4,1,1200,2);
SET IDENTITY_INSERT WorkOrderParts OFF;
INSERT INTO ClientOrdersFlat (ClientFio, ClientPhone, CarBrand, CarModel, CarPlate, CarYear,
 MechanicFio, MechanicSpecialty, ServiceName, ServicePrice, OrderDate, PartName, PartPrice, PartQty)
VALUES
 (N'Кравченко Денис Андреевич',N'+79161234567',N'Toyota',N'Camry',N'А123ВС777',2018,N'Иванов Иван Иванович',N'двигатель',N'замена масла',3500,'2026-03-12',N'Масло моторное 5W-30',1200,2),
 (N'Кравченко Денис Андреевич',N'+79161234567',N'Toyota',N'Camry',N'А123ВС777',2018,N'Иванов Иван Иванович',N'двигатель',N'диагностика двигателя',2000,'2026-03-12',N'Свеча зажигания',900,4),
 (N'Смирнова Анна Сергеевна',N'+79167654321',N'Kia',N'Rio',N'В234ОП199',2020,N'Петров Пётр Петрович',N'электрика',N'замена аккумулятора',1800,'2026-03-15',N'Аккумулятор 60Ah',6500,1),
 (N'Кузнецов Валерий Александрович',N'+79165551234',N'BMW',N'X5',N'С345КР750',2017,N'Сидоров Сидор Сидорович',N'ходовая часть',N'замена тормозных колодок',4200,'2026-03-18',N'Колодки передние',3800,1),
 (N'Новиков Кирилл Валерьевич',N'+79163332211',N'Hyundai',N'Solaris',N'Д456УК123',2019,N'Иванов Иван Иванович',N'двигатель',N'замена масла',3200,'2026-03-20',N'Масло моторное 5W-30',1200,2);
GO
