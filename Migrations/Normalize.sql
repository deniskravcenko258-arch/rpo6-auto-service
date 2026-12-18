-- Один заказ в исходном журнале определяется машиной, датой и механиком.
INSERT INTO Clients(FullName, Phone)
SELECT DISTINCT ClientFio, ClientPhone FROM ClientOrdersFlat WHERE true ON CONFLICT(Phone) DO NOTHING;
INSERT INTO Brands(Name) SELECT DISTINCT CarBrand FROM ClientOrdersFlat WHERE true ON CONFLICT(Name) DO NOTHING;
INSERT INTO Mechanics(FullName, Specialty)
SELECT DISTINCT MechanicFio, MechanicSpecialty FROM ClientOrdersFlat WHERE true ON CONFLICT(FullName) DO NOTHING;
INSERT INTO Cars(ClientId, BrandId, Model, PlateNumber, Year)
SELECT DISTINCT c.Id, b.Id, r.CarModel, r.CarPlate, r.CarYear
FROM ClientOrdersFlat r JOIN Clients c ON c.Phone=r.ClientPhone JOIN Brands b ON b.Name=r.CarBrand
WHERE true ON CONFLICT(PlateNumber) DO NOTHING;

-- В каталог берём последнюю цену. Стоимость в заказе сохраняем на дату ремонта.
INSERT INTO ServiceTypes(Name, BasePrice)
SELECT ServiceName, ServicePrice FROM ClientOrdersFlat WHERE true ORDER BY OrderDate DESC, Id DESC
ON CONFLICT(Name) DO NOTHING;
INSERT INTO Parts(Name, Price)
SELECT PartName, PartPrice FROM ClientOrdersFlat WHERE true ORDER BY OrderDate DESC, Id DESC
ON CONFLICT(Name) DO NOTHING;

INSERT INTO WorkOrders(ClientId, CarId, MechanicId, OrderDate, Status)
SELECT DISTINCT c.Id, a.Id, m.Id, r.OrderDate, 'done'
FROM ClientOrdersFlat r JOIN Clients c ON c.Phone=r.ClientPhone
JOIN Cars a ON a.PlateNumber=r.CarPlate JOIN Mechanics m ON m.FullName=r.MechanicFio
WHERE NOT EXISTS (SELECT 1 FROM WorkOrders w WHERE w.CarId=a.Id AND w.MechanicId=m.Id AND w.OrderDate=r.OrderDate);

CREATE TEMP VIEW ImportedLines AS
SELECT w.Id AS OrderId, r.* FROM ClientOrdersFlat r
JOIN Cars a ON a.PlateNumber=r.CarPlate JOIN Mechanics m ON m.FullName=r.MechanicFio
JOIN WorkOrders w ON w.CarId=a.Id AND w.MechanicId=m.Id AND w.OrderDate=r.OrderDate;

INSERT INTO WorkOrderServices(WorkOrderId, ServiceTypeId, Price, Quantity)
SELECT r.OrderId, s.Id, r.ServicePrice, 1 FROM ImportedLines r JOIN ServiceTypes s ON s.Name=r.ServiceName
WHERE true ON CONFLICT(WorkOrderId, ServiceTypeId) DO NOTHING;
INSERT INTO WorkOrderParts(WorkOrderId, PartId, Price, Quantity)
SELECT r.OrderId, p.Id, r.PartPrice, r.PartQty FROM ImportedLines r JOIN Parts p ON p.Name=r.PartName
WHERE true ON CONFLICT(WorkOrderId, PartId) DO NOTHING;
DROP VIEW ImportedLines;
