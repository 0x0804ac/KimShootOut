internal interface ITypeController
{
    void Reset();
    void Tick(PlayerController player, IPlayerInput input);
}
