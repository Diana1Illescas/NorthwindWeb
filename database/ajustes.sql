-- Ajustes sobre el script northwind.sql para compatibilidad con EF Core

CREATE SEQUENCE IF NOT EXISTS orders_order_id_seq;
SELECT setval('orders_order_id_seq', (SELECT COALESCE(MAX(order_id), 0) FROM orders));
ALTER TABLE orders ALTER COLUMN order_id SET DEFAULT nextval('orders_order_id_seq');
ALTER SEQUENCE orders_order_id_seq OWNED BY orders.order_id;

ALTER TABLE orders        ALTER COLUMN freight    TYPE numeric(10,2);
ALTER TABLE order_details ALTER COLUMN unit_price TYPE numeric(10,2);
ALTER TABLE order_details ALTER COLUMN discount   TYPE numeric(4,2);
ALTER TABLE products      ALTER COLUMN unit_price TYPE numeric(10,2);
