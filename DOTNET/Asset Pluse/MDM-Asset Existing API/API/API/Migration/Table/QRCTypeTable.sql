CREATE TABLE qrc_types (
     id SERIAL PRIMARY KEY,
    type_name VARCHAR(50) UNIQUE NOT NULL, -- e.g. 'Complaint', 'Request', 'Query'
    description TEXT
);


INSERT INTO qrc_types (type_name,description) VALUES 
('Query','Query');
INSERT INTO qrc_types (type_name,description) VALUES 
('Request','Request');
INSERT INTO qrc_types (type_name,description) VALUES 
('Complaint','Complaint');
--select * from qrc_types
