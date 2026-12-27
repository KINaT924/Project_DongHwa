using UnityEngine;

namespace DongHwa.Zone
{
    // Resume and swap before Player (-20). Never lose the opening click of a trial.
    [DefaultExecutionOrder(-50)]
    public sealed class CampInputPhase : MonoBehaviour
    {
        internal ZoneRun Owner;
        void Update()
        {
            if(Owner && Owner.isActiveAndEnabled) Owner.TickCamp();
        }
    }
}
