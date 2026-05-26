-- Legacy-система (глава 3.2 ВКР): клиенты и заказы.
create table if not exists customers (
    id serial primary key,
    full_name varchar(200) not null,
    phone varchar(50) not null,
    email varchar(200) not null
);

create table if not exists orders (
    id serial primary key,
    customer_id integer not null references customers (id),
    amount numeric(18, 2) not null,
    status_code integer not null check (status_code between 0 and 3),
    created_date varchar(30) not null,
    created_date_utc timestamp not null default now()
);

create index if not exists ix_orders_created_date_utc on orders (created_date_utc);
