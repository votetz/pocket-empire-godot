using PocketEmpire.Entities;

namespace PocketEmpire.Fsm;

public interface State
{
    void Enter(Unit unit);
    void Update(Unit unit, PocketEmpire.World.World world);
    void Exit(Unit unit);
}
