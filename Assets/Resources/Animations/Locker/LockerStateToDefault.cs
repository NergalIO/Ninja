using Ninja.Gameplay.InteractionObjects.DefaultObjects;
using UnityEngine;

public class LockerStateToDefault : StateMachineBehaviour
{
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        var currentState = animator.GetInteger("CurrentState");
        if (currentState.Equals((int)LockerState.Locking))
            animator.SetInteger("CurrentState", (int)LockerState.Locked);
        else if (currentState.Equals((int)LockerState.Unlocking))
            animator.SetInteger("CurrentState", (int)LockerState.Unlocked);
    }
}
