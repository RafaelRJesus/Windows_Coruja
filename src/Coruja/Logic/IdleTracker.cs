namespace Coruja.Logic
{
    /// <summary>
    /// Mede há quanto tempo você não mexe no computador.
    ///
    /// O sistema informa o momento da última tecla ou movimento do mouse, mas a própria
    /// coruja aperta F15 a cada 4 minutos para manter o PC acordado, e isso também conta
    /// como atividade. Esta classe ignora a atividade que acontece logo depois da tecla
    /// da coruja, para ela conseguir perceber quando você saiu.
    /// </summary>
    public sealed class IdleTracker
    {
        /// <summary>Atividade até este tempo depois da tecla da coruja é considerada dela.</summary>
        public const uint PingWindowMs = 500;

        private uint _seenInput;
        private uint _lastRealInput;
        private bool _started;

        /// <summary>
        /// Atualiza com os relógios do sistema (em milissegundos) e devolve os segundos sem atividade sua.
        /// </summary>
        /// <param name="lastInputMs">Momento da última atividade informado pelo sistema.</param>
        /// <param name="lastPingMs">Momento da última tecla enviada pela coruja (0 = nunca).</param>
        /// <param name="nowMs">Agora.</param>
        public double Update(uint lastInputMs, uint lastPingMs, uint nowMs)
        {
            if (!_started)
            {
                _started = true;
                _seenInput = lastInputMs;
                _lastRealInput = lastInputMs;
            }
            else if (lastInputMs != _seenInput)
            {
                _seenInput = lastInputMs;
                bool fromOwl = lastPingMs != 0 && unchecked(lastInputMs - lastPingMs) <= PingWindowMs;
                if (!fromOwl) _lastRealInput = lastInputMs;
            }
            return unchecked(nowMs - _lastRealInput) / 1000.0;   // unchecked: o relógio do Windows dá a volta a cada 49 dias
        }
    }
}
