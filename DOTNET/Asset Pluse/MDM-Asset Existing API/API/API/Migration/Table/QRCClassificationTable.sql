CREATE TABLE qrc_classifications (
    id SERIAL PRIMARY KEY,
	
    parent_id INT REFERENCES qrc_classifications(id) ON DELETE CASCADE,
    level INT NOT NULL CHECK (level IN (1, 2, 3)), -- 1=Category, 2=Subcategory, 3=Type
    name VARCHAR(150) NOT NULL,
    description TEXT,
    is_active BOOLEAN DEFAULT TRUE,
    UNIQUE (parent_id, name)
);
 
INSERT INTO qrc_classifications (level, name)
VALUES ('1', 'Smart Meter Related');

-- Level 2: Subcategories
INSERT INTO qrc_classifications (parent_id, level, name)
VALUES 
(1, 2, 'Prepaid Related'),
(1, 2, 'Meter Related');

-- Level 3: Types under "Prepaid Related"
INSERT INTO qrc_classifications (parent_id, level, name)
VALUES
(2, 3, 'Balance Positive but Meter Disconnected'),
(2, 3, 'Recharge done but Balance not update'),
(2, 3, 'SMS/Notification Not Received'),
(2, 3, 'Meter Not in Communication');

-- Level 3: Types under "Meter Related"
INSERT INTO qrc_classifications (parent_id, level, name)
VALUES
(3, 3, 'Display in meter but no supply at consumer home'),
(3, 3, 'Loose Connection at terminal'),
(3, 3, 'Meter Sparking'),
(3, 3, 'Output wire/Input wire removed from Meter'),
(3, 3, 'Meter Bypass'),
(3, 3, 'Meter Glass/Box Broken'),
(3, 3, 'Meter Not Properly Clamped/Installed'),
(3, 3, 'Meter Relocation'),
(3, 3, 'Meter Reading Jump/Reverse'),
(3, 3, 'Meter Burnt'),
(3, 3, 'Meter Faulty/Not Working'),
(3, 3, 'Meter Not Sealed/Broken'),
(3, 3, 'No Display/Display Not Visible/Powered Off'),
(3, 3, 'Push button not working/LCRF Not Working');