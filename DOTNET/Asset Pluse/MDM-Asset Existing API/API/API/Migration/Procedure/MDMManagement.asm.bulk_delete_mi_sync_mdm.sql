-- PROCEDURE: asm.bulk_delete_mi_sync_mdm()

-- DROP PROCEDURE IF EXISTS asm.bulk_delete_mi_sync_mdm();

CREATE OR REPLACE PROCEDURE asm.bulk_delete_mi_sync_mdm(
	)
LANGUAGE 'plpgsql'
AS $BODY$
BEGIN

with removed_master_meters as (
	select me.meter_id
	from master.meters me
	left join asm.meterinstallation mi on me.meter_id = mi.mtrno
	where mi.mtrno is null
 )

 
 delete from master.meters where meter_id in (select meter_id from removed_master_meters);

 with removed_miscellanenous_meters as (
	select me.meter_id
	from master.miscellaneous_meters me
	left join asm.meterinstallation mi on me.meter_id = mi.mtrno
	where mi.mtrno is null
 )

 delete from master.miscellaneous_meters  where meter_id in (select meter_id from removed_miscellanenous_meters);
 
End
$BODY$;
 
