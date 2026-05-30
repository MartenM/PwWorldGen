namespace PwWorldGen.App.Services.Generator.Step;

public interface IWorldGeneratorStep
{
    public string StepName { get; }
    public void Apply(WorldContext context);
}