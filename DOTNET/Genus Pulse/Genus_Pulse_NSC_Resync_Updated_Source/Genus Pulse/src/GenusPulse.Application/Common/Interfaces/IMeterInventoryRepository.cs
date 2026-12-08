
using GenusPulse.Application.MeterInventory;

public interface IMeterInventoryRepository
{
    Task<IReadOnlyList<MeterInventoryDetailDto>> SearchAsync(
        string[] meterNumbers,
        CancellationToken cancellationToken);

    byte[] ExportInspectionExcel(
        IReadOnlyCollection<MeterInventoryExcelRow> rows,
        bool eligible);

    Task<MeterInventoryResultDto> ChangeToInventoryAsync(
        string[] meterNumbers,
        string requestedBy,
        CancellationToken cancellationToken);
}
