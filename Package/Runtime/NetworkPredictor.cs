using System;

namespace Tetsuverse.Gacha.Network
{
    public class NetworkPredictor
    {
        private byte[] _lastKnownPlayer1Input;
        private byte[] _lastKnownPlayer2Input;

        public NetworkPredictor()
        {
            // Inicializa com dados neutros/vazios para evitar NullReferenceException
            _lastKnownPlayer1Input = Array.Empty<byte>();
            _lastKnownPlayer2Input = Array.Empty<byte>();
        }

        /// <summary>
        /// Atualiza o histórico interno com o último input real e confirmado recebido da rede.
        /// </summary>
        public void UpdateLastRealInput(byte playerId, byte[] realInputData)
        {
            if (realInputData == null) return;

            // Clona o array de bytes para garantir integridade de dados na memória do motor
            byte[] inputCopy = new byte[realInputData.Length];
            Array.Copy(realInputData, inputCopy, realInputData.Length);

            if (playerId == 1)
                _lastKnownPlayer1Input = inputCopy;
            else if (playerId == 2)
                _lastKnownPlayer2Input = inputCopy;
        }

        /// <summary>
        /// Gera uma previsão determinística de input para um jogador cujo pacote atrasou na internet.
        /// Abordagem de mercado: Replica o último estado conhecido (Ex: se estava andando/segurando botão, assume que continua).
        /// </summary>
        public byte[] PredictInput(byte playerId)
        {
            byte[] lastInput = (playerId == 1) ? _lastKnownPlayer1Input : _lastKnownPlayer2Input;

            if (lastInput == null || lastInput.Length == 0)
            {
                // Se nunca recebemos nenhum input desse jogador, prevemos um comando neutro (vazio)
                return Array.Empty<byte>();
            }

            // Retorna uma cópia da previsão para a esteira de simulação do frame atual
            byte[] predictedCopy = new byte[lastInput.Length];
            Array.Copy(lastInput, predictedCopy, lastInput.Length);
            return predictedCopy;
        }

        /// <summary>
        /// Compara de forma binária se o input real que chegou da internet bate exatamente com a previsão simulada.
        /// Útil para o motor decidir se precisa disparar um Rollback ou continuar a partida direto.
        /// </summary>
        public bool IsPredictionCorrect(byte[] predictedData, byte[] realData)
        {
            if (predictedData == null && realData == null) return true;
            if (predictedData == null || realData == null) return false;
            if (predictedData.Length != realData.Length) return false;

            // Varredura binária direta na memória (Performance máxima síncrona)
            for (int i = 0; i < predictedData.Length; i++)
            {
                if (predictedData[i] != realData[i]) return false; // Desincronização detectada!
            }

            return true; // Previsão perfeita!
        }

        public void Reset()
        {
            _lastKnownPlayer1Input = Array.Empty<byte>();
            _lastKnownPlayer2Input = Array.Empty<byte>();
        }
    }
}
