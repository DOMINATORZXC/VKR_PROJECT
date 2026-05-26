-- Тестовые данные для экспериментов (глава 3.4): 100 клиентов, 500 заказов.
truncate table orders restart identity cascade;
truncate table customers restart identity cascade;

insert into customers (full_name, phone, email)
select
    'Клиент ' || g,
    '+7900' || lpad(g::text, 7, '0'),
    'client' || g || '@example.com'
from generate_series(1, 100) as g;

insert into orders (customer_id, amount, status_code, created_date, created_date_utc)
select
    1 + floor(random() * 100)::int,
    round((random() * 49000 + 100)::numeric, 2),
    floor(random() * 4)::int,
    to_char(ts, 'YYYY-MM-DD"T"HH24:MI:SS"Z"'),
    ts
from (
    select now() - (random() * interval '60 days') as ts
    from generate_series(1, 500)
) as generated;
