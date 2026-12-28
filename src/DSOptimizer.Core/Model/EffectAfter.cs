namespace DSOptimizer.Core.Model;

/// <summary>Kiedy widać skutek zastosowanej albo cofniętej pozycji, gdy nie od razu, a restart komputera nie jest potrzebny.</summary>
public enum EffectAfter
{
    /// <summary>Po ponownym uruchomieniu Eksploratora.</summary>
    ExplorerRestart,

    /// <summary>Po wylogowaniu i ponownym zalogowaniu.</summary>
    SignIn,
}
