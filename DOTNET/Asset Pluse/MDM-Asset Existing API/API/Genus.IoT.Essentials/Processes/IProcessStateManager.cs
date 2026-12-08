using System.Collections.Generic;

namespace Genus.IoT.Essentials.Processes
{
    public interface IProcessStateManager
    {
        ProcessSettings GetProcessSettings(string processID);

        ProcessState GetProcessState(string processID);
       
        void UpdateProcessState(ProcessState processState); 
    }
}