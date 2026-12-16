# ER-схема (просто)

Clients 1 --- * Cars
Clients 1 --- * WorkOrders
Brands  1 --- * Cars
Mechanics 1 --- * WorkOrders
WorkOrders 1 --- * OrderServices
ServiceTypes 1 --- * OrderServices
WorkOrders 1 --- * OrderParts
Parts 1 --- * OrderParts

Всего таблиц: 9.
