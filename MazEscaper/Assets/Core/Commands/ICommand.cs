namespace Core
{
    public interface ICommand
    {
        public void Execute(GameState state);
    }
}