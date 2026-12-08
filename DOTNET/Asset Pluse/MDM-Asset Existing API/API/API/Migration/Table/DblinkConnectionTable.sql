 CREATE TABLE public.db_connections (
    id SERIAL PRIMARY KEY,
    name TEXT,
    host TEXT,
    port int,
    dbname TEXT,
    username TEXT,
    password TEXT
);
 INSERT INTO db_connections (name, host,port, dbname, username, password)
VALUES ('mdms', '10.95.12.12',6655, 'mdm_app_db', 'appadmin', 'Admin@#2024');
 INSERT INTO db_connections (name, host,port, dbname, username, password)
VALUES ('smartppem', '10.95.12.12',6655, 'smartppem', 'appadmin', 'Admin@#2024');