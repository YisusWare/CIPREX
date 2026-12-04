using Game.Level;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// En una escalera (sección 6.3): sube y baja sin gravedad, centrado en la escalera.
    /// - Izquierda o derecha solo cambian hacia dónde mira.
    /// - Mientras dispara o usa una habilidad deja de trepar: arriba y abajo apuntan.
    /// - Salto: salto normal; durante ladderRegrabDelay no se puede volver a agarrar.
    /// - Sin dash.
    /// - Arriba del todo sale y queda de pie sobre la escalera; abajo del todo se baja, o cae si la
    ///   escalera cuelga en el aire.
    /// </summary>
    public class ClimbState : LocomotionState
    {
        LadderInfo ladder;
        float velocityY;

        public ClimbState(PlayerContext ctx, LocomotionFSM fsm) : base(ctx, fsm) { }

        /// <summary>Se está moviendo (para animar o congelar FullBody_Climb).</summary>
        public bool IsMoving => Mathf.Abs(velocityY) > 0.01f;

        /// <summary>Los pies están en el último tramo de arriba (FullBody_ClimbTop).</summary>
        public bool NearTop => ladder.topY - Motor.Body.position.y < Data.ladderTopZone;

        public void SetLadder(LadderInfo info) => ladder = info;

        public override void Enter()
        {
            fsm.OnGrounded(); // recarga el air dash y quita el impulso del dash
            velocityY = 0f;
            Ladders.SetIgnoreTops(Motor.Collider, true);
            Vector2 p = Motor.Body.position;
            Motor.Body.position = new Vector2(ladder.centerX, Mathf.Min(p.y, ladder.topY - 0.0625f));
            Motor.Velocity = Vector2.zero;
            Input.Dash.Clear();
        }

        public override void Exit()
        {
            Ladders.SetIgnoreTops(Motor.Collider, false);
            velocityY = 0f;
        }

        public override void Tick(float dt)
        {
            UpdateFacing();
            Input.Dash.Clear(); // sin dash en la escalera

            if (Input.Jump.Consume())
            {
                fsm.LadderRegrabTimer = Data.ladderRegrabDelay;
                fsm.GoAirborne(AirborneEntry.Jump);
                return;
            }

            bool acting = ctx.Action != null && ctx.Action.IsActing;
            velocityY = acting ? 0f : Input.MoveY * Data.climbSpeed;

            float feet = Motor.Body.position.y;
            if (velocityY > 0f && feet >= ladder.topY)
            {
                ExitTop();
                return;
            }
            if (velocityY < 0f && feet <= ladder.bottomY)
            {
                fsm.LadderRegrabTimer = Data.ladderRegrabDelay;
                if (Motor.IsGrounded) fsm.GoGrounded();
                else fsm.GoAirborne(AirborneEntry.Fall);
            }
        }

        public override void FixedTick(float dt) => Motor.Velocity = new Vector2(0f, velocityY);

        void ExitTop()
        {
            Motor.Body.position = new Vector2(ladder.centerX, ladder.topY);
            Motor.Velocity = Vector2.zero;
            fsm.GoGrounded();      // Exit vuelve a activar la plataforma de arriba
            Motor.UpdateContacts(); // para que el estado de suelo no la pierda antes del siguiente paso de física
        }
    }
}
