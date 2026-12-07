namespace APCommun.Tests.Outils
{
    /// <summary>
    /// Pour les événements temps réel : le ViewModel recharge en tâche de fond,
    /// on attend donc (au plus 2 secondes) que la condition devienne vraie.
    /// </summary>
    public static class Attente
    {
        public static async Task JusquA(Func<bool> condition, int delaiMaxMs = 2000)
        {
            DateTime limite = DateTime.Now.AddMilliseconds(delaiMaxMs);
            while (!condition())
            {
                if (DateTime.Now > limite) throw new TimeoutException("La condition attendue ne s'est pas produite.");
                await Task.Delay(10);
            }
        }
    }
}
