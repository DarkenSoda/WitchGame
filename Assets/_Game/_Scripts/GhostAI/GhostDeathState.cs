using LitMotion;
using UnityEngine;

namespace WitchGame.GhostAI
{
    public class GhostDeathState : IGhostState
    {
        private readonly GhostController controller;
        private MotionHandle deathMotionHandle;

        public GhostDeathState(GhostController controller)
        {
            this.controller = controller;
        }

        public void Enter()
        {
            controller.DisableCollisions();

            deathMotionHandle = LMotion.Create(controller.transform.localScale, Vector3.zero, controller.DeathAnimationDuration)
                .WithEase(Ease.InBack)
                .WithOnComplete(() => Object.Destroy(controller.gameObject))
                .Bind(scale => controller.transform.localScale = scale);
        }

        public void Update()
        {
        }

        public void Exit()
        {
            if (deathMotionHandle.IsActive())
            {
                deathMotionHandle.Cancel();
            }
        }
    }
}
