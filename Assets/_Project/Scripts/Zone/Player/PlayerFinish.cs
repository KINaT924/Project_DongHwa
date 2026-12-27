using UnityEngine;

namespace DongHwa.Zone
{
    public partial class Player
    {
        bool finishing;
        float finishStart, stepBack, stepTaken;
        Vector2 finishAim;

        internal void ReceiveSpirit(Vector2 look)
        {
            Apply(baseCharacter);
            StopKnockback();
            finishing = InStory = true;
            StoryPose(look, false);
        }

        // Let the deciding strike complete. No new input or hit test after victory.
        internal void FinishStrike(Vector2 defeated)
        {
            finishing = true;
            finishStart = Time.time;
            bufferedCut = bufferedReap = queuedCharge = waitingForCharge = false;
            Vector2 d = defeated - (Vector2)transform.position;
            finishAim = d.sqrMagnitude > .01f ? d.normalized : facing;
            stepBack = State == ActionState.Reap ? 0 : Mathf.Clamp(1.85f - d.magnitude, 0, .94f);
            stepTaken = 0;
        }

        void FinishPose()
        {
            facing = finishAim;
            switch (State)
            {
                case ActionState.Impact:
                case ActionState.Recover:
                    TickHeavy();
                    break;
                case ActionState.Reap:
                    TickReap();
                    break;
                case ActionState.Combo:
                    float held = Mathf.Min(Time.deltaTime, hitPause);
                    hitPause -= held;
                    clockDelay += held;
                    combo.Tick(Time.time - clockDelay);
                    if (!combo.Active) Enter(ActionState.Free);
                    break;
            }
            float age = Time.time - finishStart;
            if (age < .45f || State != ActionState.Free) return;
            float move = Mathf.SmoothStep(0, stepBack, Mathf.InverseLerp(.45f, .83f, age));
            Vector2 before = transform.position;
            Move(-finishAim * (move - stepTaken));
            strideStep = (Vector2)transform.position - before;
            stepTaken = move;
            if (age < .88f) return;
            InStory = true;
            StoryPose(finishAim, false);
        }
    }
}
