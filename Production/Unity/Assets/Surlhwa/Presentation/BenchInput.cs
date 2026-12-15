using System;
using Surlhwa.Domain;
using UnityEngine;

namespace Surlhwa.Presentation
{
    public sealed partial class SliceInputAdapter
    {
        // A grip owns continuous input. The book, guide and cancel keys remain available.
        internal void CaptureBench(bool capture)
        {
            Release();
            foreach(var action in actions) {
                if(action.name=="back" || action.name=="codex" || action.name=="guide") continue;
                if(capture) action.Disable();
                else if(isActiveAndEnabled) action.Enable();
            }
        }

        internal void AimSpoon(Vector2 center)
        {
            if(view!=null) mixing=view.ScreenToWorldPoint(new Vector3(center.x,center.y,1));
        }

        // The controller calls either this path or Step for a frame, never both.
        internal LiquidMovement GripSample(string tool,Vector2 sample,float seconds,bool fine=false)
        {
            AcceptedLiquidThisStep=AcceptedStirThisStep=AcceptedShakeThisStep=false;
            if(session?.CanInteract!=true || session.Brew==null || seconds<=0 || (held!=null && held!=tool)) return null;
            long micros=(long)Math.Round(Math.Min(seconds,.25)*1000000);
            if(micros<=0) return null;
            if(held==null && tool!="stir" && tool!="shake" && tool!="tip_mixing") {
                Begin(tool);
                if(held!=tool) return null;
            }
            LiquidMovement movement=null;
            session.ExecuteBrew(++serial,b=>{
                if(held==null) {
                    if(tool=="stir") b.BeginStir(sample.x,sample.y);
                    else if(tool=="shake") b.BeginShake(0);
                    else b.BeginTransfer(ContainerRole.Mixing,ContainerRole.Serving,BrewAction.PourFromContainer);
                    if(!b.StirActive && !b.ShakeActive && !b.FlowActive) return;
                    held=tool; ReleasedTool=Feedback=null;
                }
                if(tool=="stir") {
                    double before=b.StirAcceptedDegrees;
                    b.MoveStir(sample.x,sample.y,micros);
                    AcceptedStirThisStep=b.StirAcceptedDegrees>before;
                    if(AcceptedStirThisStep) SpoonAngle=Mathf.Atan2(sample.y,sample.x)*Mathf.Rad2Deg;
                } else if(tool=="shake") {
                    int reversals=b.ShakeReversals;
                    ShakePosition=sample.x;
                    b.MoveShake(ShakePosition,micros);
                    AcceptedShakeThisStep=b.ShakeReversals>reversals;
                } else {
                    if(tool=="float") {
                        FloatIntensity=Mathf.Clamp01(sample.x); FloatHeight=Mathf.Clamp01(sample.y);
                        movement=b.UpdateFloat(micros,(decimal)FloatIntensity,FloatHeight);
                    } else movement=b.UpdateFlow(micros,1,fine);
                    AcceptedLiquidThisStep=movement.AcceptedMl>0;
                }
            });
            return movement;
        }
    }
}
