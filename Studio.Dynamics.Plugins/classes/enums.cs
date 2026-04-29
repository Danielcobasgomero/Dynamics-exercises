using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Studio.Dynamics.Plugins.classes
{
    public enum TechnicalServiceState
    {
        Open = 0,
        Completed = 1,
        Canceled = 2,
        Scheduled = 3,
    }

    public enum StatusReason
    {
        Assigned = 1,
        Completed = 2,
        Canceled = 3,
        Scheduled = 4,
        InProgress = 100000001,
        OnHold = 100000002,
        Unresolved = 100000003,
        RepairRequired = 100000004
    }

    public enum TechnicalServiceType
    {
        Inspection = 0,
        Installation = 1,
        Repair = 2,
        Maintenance = 3
    }
}
