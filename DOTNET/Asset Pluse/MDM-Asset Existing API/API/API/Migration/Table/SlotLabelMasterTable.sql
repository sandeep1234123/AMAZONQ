CREATE TABLE public.master_slots (
    id SERIAL PRIMARY KEY,
    slot_label TEXT,         -- e.g., '06:00-07:00'
    start_time TIME,         -- e.g., '06:00:00'
    end_time TIME  ,
	is_active boolean default true
);

select * from public.master_slots
Insert into public.master_slots(id,slot_label,start_time,end_time)
values(1,'06:00-07:00','06:00:00','07:00:00'),
(2,'07:00-11:00','07:00:00','11:00:00'),
(3,'11:00-18:00','11:00:00','18:00:00')
,(4,'18:00-23:00','18:00:00','23:00:00')
,(5,'23:00-06:00','23:00:00','06:00:00')