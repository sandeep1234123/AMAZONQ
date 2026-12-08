create table device_type_master (
    id smallserial primary key,
    device_type varchar(30) unique not null
);

insert into device_type_master(device_type)
values
('meter'),
('smart_nic'),
('gateway');

CREATE TABLE     device_status_master (
     id SMALLINT PRIMARY KEY,
    status_name VARCHAR(50) NOT NULL,
    description VARCHAR(200)
);
INSERT INTO device_status_master(id, status_name, description) VALUES
(1,'AVAILABLE','Device available in inventory'),
(2,'INSTALLED','Device installed in field'),
(3,'REMOVED','Device removed from location'),
(4,'FAULTY','Device faulty'),
(5,'SCRAPPED','Device scrapped'),
(6,'UNDER_REPAIR','Device under repair'),
(7,'IN_TRANSIT','Device moving between locations');

CREATE TABLE   installation_status_master (
     id SMALLINT PRIMARY KEY,
    status_name VARCHAR(50),
    description VARCHAR(200)
);
INSERT INTO installation_status_master VALUES
(1,'INSTALLED','Device installed successfully'),
(2,'REMOVED','Device removed'),
(3,'REPLACED','Device replaced by another device'),
(4,'REINSTALLED','Device installed again'),
(5,'PENDING_SYNC','Waiting for MDM sync'),
(6,'SYNCED','Synced with MDM');

CREATE TABLE IF NOT EXISTS  public.installation_type_master
(
     id SMALLINT PRIMARY KEY,
    installation_type_name VARCHAR(50) NOT NULL,
    device_category VARCHAR(20) NOT NULL,
    description VARCHAR(200),
    is_active BOOLEAN DEFAULT TRUE,
    created_at TIMESTAMP DEFAULT NOW()
);
INSERT INTO public.installation_type_master
( id, installation_type_name, device_category, description)
VALUES
(1,'WC Meter','METER','Whole Current Meter'),
(2,'LTCT Meter','METER','Low Tension CT Meter'),
(3,'HTCT Meter','METER','High Tension CT Meter'),
(4,'Smart NIC','COMMUNICATION','NIC communication module installed with meter'),
(5,'Gateway','COMMUNICATION','Gateway device installed at DT / Feeder level'),
(6,'Feeder Meter','Meter','Feeder Meter'),
(7,'DT Meter','Meter','DT Meter');

create table device_master (
    id bigserial primary key,

    device_type_id smallint references device_type_master(id),

    serial_number varchar(100) not null,

    imei varchar(50),

    manufacturer varchar(100),

    device_status_id smallint references device_status_master(id),

    createdat timestamp default now()
,updatedat timestamp   null

);

CREATE TABLE device_installation_log
(
id BIGSERIAL PRIMARY KEY,
request_id UUID,
request_timestamp TIMESTAMP,
request_payload JSONB,
response_payload JSONB,
created_at TIMESTAMP DEFAULT now()
);


create table device_installation (
    id bigserial primary key,
    device_id bigint references device_master(id),
    consumerno varchar(50),
    ofclhrchy int references hierarchy(id) null,
    nethrchy int references network_hierarchy(id) null,
    installation_datetime timestamp,
    latitude numeric(10,7),
    longitude numeric(10,7),
    installation_type_id SMALLINT    REFERENCES installation_type_master(id),

    is_sm_to_sm boolean default false,
    installation_status_id SMALLINT    REFERENCES installation_status_master(id),
    created_at timestamp default now()
,updatedat timestamp   null

);




