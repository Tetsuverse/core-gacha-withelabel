using System;
using System.Collections.Generic;

namespace Tetsuverse.Gacha.Network
{
    [Serializable]
    public struct GameInputFrame
    {
        public int frameId;
        public byte[] player1InputData; // Dados puros do Jogador 1 (Pode ser TCG ou Action)
        public byte[] player2InputData; // Dados puros do Jogador 2
    }

    public class RollbackInputBuffer
    {
        // Buffer circular que armazena as entradas de cada frame histórico da partida
        private readonly Dictionary<int, GameInputFrame> _inputHistory = new Dictionary<int, GameInputFrame>();
        
        // Quantidade máxima de frames armazenados no passado para o retrocesso (Geralmente 1 ou 2 segundos de jogo, ex: 60 a 120 frames)
        private readonly int _maxBufferSize;

        public RollbackInputBuffer(int maxBufferSize = 120)
        {
            _maxBufferSize = maxBufferSize;
        }

        /// <summary>
        /// Registra os dados de input brutos de um jogador em um frame específico.
        /// </summary>
        public void AddInput(int frameId, byte playerId, byte[] inputData)
        {
            if (!_inputHistory.TryGetValue(frameId, out GameInputFrame existingFrame))
            {
                existingFrame = new GameInputFrame { frameId = frameId };
            }

            if (playerId == 1)
                existingFrame.player1InputData = inputData;
            else if (playerId == 2)
                existingFrame.player2InputData = inputData;

            _inputHistory[frameId] = existingFrame;

            // Limpeza automática para evitar vazamento de memória (Memory Leak) mantendo apenas o histórico necessário
            if (_inputHistory.Count > _maxBufferSize)
            {
                int oldestFrameToRemove = frameId - _maxBufferSize;
                _inputHistory.Remove(oldestFrameToRemove);
            }
        }

        /// <summary>
        /// Recupera o estado completo de entradas de um frame específico para checagem ou re-simulação (Rollback).
        /// </summary>
        public bool TryGetFrameInputs(int frameId, out GameInputFrame outFrame)
        {
            return _inputHistory.TryGetValue(frameId, out outFrame);
        }

        public void Clear()
        {
            _inputHistory.Clear();
        }
    }
}
