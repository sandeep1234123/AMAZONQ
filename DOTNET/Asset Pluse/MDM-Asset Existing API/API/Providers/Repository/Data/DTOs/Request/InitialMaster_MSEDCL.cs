using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Request
{

    public class InitialMaster_MSEDCL
    {
        #nullable enable
        public string? REQUEST_ID { get; set; }
        public string? BU { get; set; }
        public string? SS_NO { get; set; }
        public string? FED_NO { get; set; }
        public string? DTC_CODE { get; set; }
        public string? FEEDER_DTC_METER_FLAG { get; set; }
        public string? ADD_REPLACE_FLAG { get; set; }
        public string? CTPT_FLAG { get; set; }
        public string? METER_REFERENCE { get; set; }
        public string? METER_TYPE_ID { get; set; }
        public string? MF { get; set; }
        public string? DIGITS { get; set; }
        public DateTime? INSTALL_DATE { get; set; }
        public string? INITIAL_READING_IMP { get; set; }
        public string? INITIAL_READING_EXP { get; set; }
        public DateTime? INITIAL_READING_DATE { get; set; }
        public string? SCHEME_CODE { get; set; }
        public string? SCHEME_NAME { get; set; }
        public string? SEAL_DETAILS { get; set; }
        public string? METER_PHASE_ID { get; set; }
        public string? METER_AMP { get; set; }
        public string? LAB_NO { get; set; }
        public DateTime? TESTING_DATE { get; set; }
        public DateTime? RECEIVED_DATE { get; set; }
        public string? CREATED_BY { get; set; }
        public DateTime? CREATED_DATE { get; set; }
        public string? UPDATED_BY { get; set; }
        public DateTime? UPDATED_DATE { get; set; }
        public string? INSTALL_BY { get; set; }
        public string? FROM_BU { get; set; }
        public string? TO_BU { get; set; }
        public string? FROM_TOWN_ID { get; set; }
        public string? TO_TOWN_ID { get; set; }
        public string? METER_CT_RATIO_NUM { get; set; }
        public string? METER_CT_RATIO_DEN { get; set; }
        public string? METER_PT_RATIO_NUM { get; set; }
        public string? METER_PT_RATIO_DEN { get; set; }
        public string? IMPORT_EXPORT { get; set; }
        public string? METER_AT_EHVSIDE { get; set; }
        public string? METER_INSTALL_FROM { get; set; }
        public string? UNIT_OF_MEASUREMENT { get; set; }
        public string? CHECK_METER_FLAG { get; set; }
        public string? WITHIN_GUARANTEE { get; set; }
        public string? REUSABLE_METER { get; set; }
        public string? SOURCE { get; set; }
        public string? REMARKS { get; set; }
        public string? MATERIAL_CODE { get; set; }
        public string? EMF { get; set; }
        public string? CONNECTED_CT_RATIO_NUM { get; set; }
        public string? CONNECTED_CT_RATIO_DEN { get; set; }
        public string? CONNECTED_PT_RATIO_NUM { get; set; }
        public string? CONNECTED_PT_RATIO_DEN { get; set; }
        public string? OLD_METER_REFERENCE { get; set; }
        public DateTime? REPLACED_DATE { get; set; }
        public string? ASSESSMENT_IMP { get; set; }
        public string? ASSESSMENT_EXP { get; set; }
        public string? READING_AT_DISCONN_IMP { get; set; }
        public string? READING_AT_DISCONN_EXP { get; set; }
        public string? CONSUMPTION_AT_DISCONN_IMP { get; set; }
        public string? CONSUMPTION_AT_DISCONN_EXP { get; set; }
        public string? REPLACED_BY_REFERENCE { get; set; }
        public string? REPLACEMENT_REASON { get; set; }
        public string? METER_STATUS_AT_DISCONN { get; set; }
        public string? OLD_CONNECTED_CT_RATIO_NUM { get; set; }
        public string? OLD_CONNECTED_CT_RATIO_DEN { get; set; }
        public string? OLD_CONNECTED_PT_RATIO_NUM { get; set; }
        public string? OLD_CONNECTED_PT_RATIO_DEN { get; set; }
        public string? OLD_CALCULATED_MF { get; set; }
        public string? CT_REPLACED_BY { get; set; }
        public DateTime? CT_REPLACED_DATE { get; set; }
#nullable restore

    }


    public class PN33ConsumerSync
    {
        public string BU { get; set; }                       // Business Unit
        public string TransactionID { get; set; }                   // TransactionID
        public string PC { get; set; }                       // Plant Code / Consumer Code
        public string BILL_MTH { get; set; }                // Billing Month
        [Required]
        public string CONSUMER_NO { get; set; }             // Consumer Number (Primary Key)
        public string NAME { get; set; }                    // Consumer Name
        public string ADDRESS1 { get; set; }                // Address Line 1
        public string ADDRESS2 { get; set; }                // Address Line 2
        public string VILLAGE { get; set; }                 // Village Name
        public string PIN { get; set; }                     // Pin Code
        public string TARIFF_CODE { get; set; }             // Tariff Code
        public string DISCONN_TAG { get; set; }             // Disconnection Tag
        public string METER1_MAKE { get; set; }             // Meter 1 Make
        public string METER_NUMBER1 { get; set; }           // Meter 1 Number
        public string METER2_MAKE { get; set; }             // Meter 2 Make
        public string METER_NUMBER2 { get; set; }           // Meter 2 Number
        public string MF1 { get; set; }                     // Multiplying Factor 1
        public string MF2 { get; set; }                     // Multiplying Factor 2
        public string CUR_READING1 { get; set; }            // Current Reading 1
        public string CUR_READING2 { get; set; }            // Current Reading 2
        public string C_METER_STATUS { get; set; }          // Meter Status
        public string MS2 { get; set; }                     // Meter Status 2
        public string AVG_UNITS1 { get; set; }              // Average Units 1
        public string MRCY { get; set; }                    // Month Reference Cycle
        public string ROUTE { get; set; }                   // Route
        public string SEQ { get; set; }                     // Sequence
        public string DTC_CODE { get; set; }                // DTC Code
        public string POLE { get; set; }                    // Pole Number
        public string SUPPLY_DATE { get; set; }             // Supply Date
        public string NO_OF_DIGITS { get; set; }            // Meter Digits
        public string LCRUNIT { get; set; }                 // LCR Unit
        public string LMONTH1 { get; set; }                 // Last Month
        public string VILLAGE_CODE { get; set; }            // Village Code
        public string MRCY_ROUTE { get; set; }              // MRCY Route
        public string PN33_FOR_READING_MTH { get; set; }    // PN33 Reading Month
        public string MOBILE_NO { get; set; }               // Consumer Mobile No
        public string IR_RF_FLAG { get; set; }              // IR/RF Meter Flag
        public string METER_PHASE_FLAG { get; set; }        // Meter Phase Flag
        public string READING_FROM_DATE { get; set; }       // Reading From Date
        public string READING_TO_DATE { get; set; }         // Reading To Date
        public string SOLAR_RT_FLAG { get; set; }           // Solar RT Flag
        public string PREV_EXPORT_KWH { get; set; }         // Previous Export kWh
        public string METER_TYPE_CODE { get; set; }         // Meter Type Code
        public string MAKE_CODE_3_DIGIT { get; set; }       // Meter Make Code
        public string GEN_METER_PREV_READING_KWH { get; set; } // General Meter Previous Reading
        public string GEN_METER_DIGIT { get; set; }         // General Meter Digits
        public string READING_DAY { get; set; }             // Reading Day
        public string NEW_PC { get; set; }                  // New PC
        public string FREQUENCY { get; set; }               // Frequency
        public string SANCTIONED_LOAD { get; set; }         // Sanctioned Load
        public string NEW_PREV_READING { get; set; }        // New Previous Reading
        public string METER_SUBTYPE { get; set; }           // Meter Subtype
        public string LAST_RECEIPT_DATE { get; set; }       // Last Receipt Date
        public string TD_PD_DATE { get; set; }              // TD/PD Date
        public string ACTIVITY_CODE { get; set; }           // Activity Code
        public string SANCTIONED_SOLAR_CAPACITY { get; set; } // Sanctioned Solar Capacity
        public string GEN_METER_PREV_METER_STATUS { get; set; } // General Meter Previous Status
        public string GEN_METER_MF { get; set; }            // General Meter MF
        public string EXP_METER_NO_OF_DIGITS { get; set; }  // Export Meter No. of Digits
        public string EXP_METER_MF { get; set; }            // Export Meter MF
        public string KWH_METER_READING { get; set; }       // kWh Meter Reading
        public string EXP_METER_READING { get; set; }       // Export Meter Reading
        public string GEN_METER_READING { get; set; }       // General Meter Reading
        public string SECTION_CODE { get; set; }            // Section Code
        public string AUTHORITY_TYPE_NEW { get; set; }      // Authority Type
        public string LAST_MONTH_CONSUMPTION { get; set; }  // Last Month Consumption
        public string FIRST_BILL_MTR_REPL_FLAG { get; set; } // First Bill Meter Replace Flag
        public string VVIP_FLAG { get; set; }               // VVIP Flag
        public string OLD_METER_REPL_UNIT { get; set; }    // Old Meter Replacement Unit
        public string FAULY_DECLARED_NORMAL_FLAG { get; set; } // Faulty Declared Normal Flag
        public string ACCURACY { get; set; }               // Accuracy
        public string LONGITUDE { get; set; }              // Longitude
        public string LATITUDE { get; set; }               // Latitude
        public string LIST_TYPE { get; set; }              // List Type
    }



}
