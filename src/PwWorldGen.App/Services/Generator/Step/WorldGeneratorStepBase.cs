using System.Drawing;

namespace PwWorldGen.App.Services.Generator.Step;

public abstract class WorldGeneratorStepBase : IWorldGeneratorStep
{
    public abstract string StepName { get; }
    public abstract void Apply(WorldContext context);

    
    public delegate void CoordinateAction(int x, int y);
    protected void ApplyToAll(WorldContext context, CoordinateAction action)
    {
        for (int x = 0; x < context.Width; x++)
        {
            for (int y = 0; y < context.Height; y++)
            {
                action.Invoke(x, y);
            }
        }
    }
}