using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Enum;

public enum SourceType
{
    Consumer,
    ConsumerOnboarded,
    //InitialMasterSync,
    //WFMKnoUpdate,
    Meter,
    MeterInstallation

}
public enum UtilitySourceType
{
    DV02, KE01, PU03,
    UPPCL,
    JBVNL,
    CSPDCL,
    JVVNL
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum LifecycleSource : short
{
    [EnumMember(Value = "NSC")]
    NSC = 1,      // New Service Connection

    [EnumMember(Value = "PD")]
    PD = 2,       // Permanent Disconnection

    [EnumMember(Value = "TD")]
    TD = 3,       // Temporary Disconnection

    [EnumMember(Value = "RC")]
    RC = 4,       // Reconnection

    [EnumMember(Value = "SWAP")]
    Swap = 5,     // Meter Replacement / Swap

    [EnumMember(Value = "MOVEOUT")]
    MoveOut = 6,  // Consumer moved out

    [EnumMember(Value = "REINSTALL")]
    Reinstall = 7, // Meter reinstallation

    [EnumMember(Value = "FAULT_REPLACE")]
    FaultReplace = 8, // Faulty meter replacement

    [EnumMember(Value = "LOAD_CHANGE")]
    LoadChange = 9 // Contract load change
}