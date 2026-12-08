using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Request
{
    public class MeterData
    {
        public Guid Id { get; set; }
        public string Project_Code { get; set; }
        public string Plant_Code { get; set; }
        public string Mid { get; set; }
        public string Full_Mid { get; set; }
        public string Device_Id { get; set; }
        public int ManufactureMonth { get; set; }
        public int ManufactureYear { get; set; }
        public string Meterfrmver { get; set; }
        public string Meter_Phase { get; set; }
        public string Meter_Wire { get; set; }
        public string With_Without_Box { get; set; }
        public string Metering_Mode { get; set; }
        public string Payment_Mode { get; set; }
        public string Relay_Status { get; set; }
        public string Meter_Accuracy_Class { get; set; }
        public string Current_Rating { get; set; }
        public string Voltage_Rating { get; set; }
        public string Meter_Constant { get; set; }
        public string Ct_Ratio { get; set; }
        public string Pt_Ratio { get; set; }
        public string LeftSeal { get; set; }
        public string RightSeal { get; set; }
        public string ModuleSeal { get; set; }
        public string Hologram1 { get; set; }
        public string Hologram2 { get; set; }
        public string Accessories1 { get; set; }
        public string Accessories2 { get; set; }
        public string Accessories3 { get; set; }
        public string Sim_Ip_Cellular { get; set; }
        public string Meter_Ip_Rf { get; set; }
        public string Module_No { get; set; }
        public string Sim_Id { get; set; }
        public string Eui_Id { get; set; }
        public string Module_Firmware { get; set; }
        public string Nic_Firmware { get; set; }
        public string Communication_Types { get; set; }
        public string TenderNo_Package_No { get; set; }
        public string Meter_Make { get; set; }
        public string Box_No { get; set; }
        public int Display_Digits { get; set; }
        public string Di_No { get; set; }
        public string Di_Date { get; set; }
        public string Received_Date { get; set; }
        public string Dc_No { get; set; }
        public string Dc_Date { get; set; }
        public string Mf { get; set; }
        public string Initial_Kwh { get; set; }
        public string Meterdlmsfwver { get; set; }
        public string Apn { get; set; }
        public string Tcp_Server_Port { get; set; }
        public string Hes_Server_Ip { get; set; }
        public string Meter_Port { get; set; }
        public string Converter_Id { get; set; }
        public string Installation_Type { get; set; }
        public string Material_Code { get; set; }
        public string Material_Type { get; set; }
        public string Accessories4 { get; set; }
        public string Accessories5 { get; set; }
        public string Accessories6 { get; set; }
        public string Accessories7 { get; set; }
        public string Battery_Hologram { get; set; }
    }
}
