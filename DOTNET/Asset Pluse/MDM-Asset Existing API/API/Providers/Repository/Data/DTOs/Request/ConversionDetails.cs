using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Providers.Repository.Data.DTOs.Request
{
    [Table("conversiondetails")]
    public class ConversionDetails
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public int Id { get; set; }

        [Required]
        [Column("accountNo")]
        [StringLength(10)]
        public string AccountNo { get; set; }

        [Column("Arrear", TypeName = "numeric(8,2)")]
        public decimal? Arrear { get; set; } = 0;

        [Column("Lpsc", TypeName = "numeric(8,2)")]
        public decimal? Lpsc { get; set; } = 0;

        [Required]
        [Column("meterNumber")]
        [StringLength(16)]
        public string MeterNumber { get; set; }

        [Column("prepaidOpeningBalance", TypeName = "numeric(8,2)")]
        public decimal? PrepaidOpeningBalance { get; set; } = 0;

        [Required]
        [Column("conversionDate")]
        public DateTime ConversionDate { get; set; }

        [Required]
        [Column("postpaidPrepaidFlag")]
        [StringLength(1)]
        public string PostpaidPrepaidFlag { get; set; } // '1' for Prepaid, '2' for Postpaid

        [Column("exportUnit", TypeName = "numeric(8,2)")]
        public decimal? ExportUnit { get; set; }

        [Required]
        [Column("transactionId")]
        [StringLength(20)]
        public string TransactionId { get; set; }

        [Column("param1")]
        [StringLength(30)]
        public string? Param1 { get; set; } = null;

        [Column("param2")]
        [StringLength(30)]
        public string? Param2 { get; set; } = null;

        [Column("statusremarks")]
        public string? StatusRemarks { get; set; } = null;

        [Column("sync1")]
        public string? Sync1 { get; set; } = "RECEIVED";

        [Column("sync1remarks")]
        public string? Sync1Remarks { get; set; } = null;

        [Column("sync2")]
        public string? Sync2 { get; set; } = "RECEIVED";

        [Column("sync2remarks")]
        public string? Sync2Remarks { get; set; } = null;

        [Column("sync3")]
        public string? Sync3 { get; set; } = "RECEIVED";

        [Column("sync3remarks")]
        public string? Sync3Remarks { get; set; } = null;
    }
}
