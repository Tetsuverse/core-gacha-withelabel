using System;
using System.Collections.Generic;

namespace Tetsuverse.Gacha.Network
{
    public class RollbackStateManager
    {
        // Linha do tempo circular que armazena os Snapshots binários do passado
        private readonly Dictionary<int, RollbackSnapshotFrame> _snapshotHistory = new Dictionary<int, RollbackSnapshotFrame>();
        
        // Janela máxima de retrocesso (Ex: 120 frames para cobrir até 2 segundos de lag de rede)
        private readonly int _maxHistorySize;

        public RollbackStateManager(int maxHistorySize = 120)
        {
            _maxHistorySize = maxHistorySize;
        }

        /// <summary>
        /// Solicita ao jogo atual que tire uma foto da sua memória lúdica e armazena essa foto indexada pelo ID do frame.
        /// </summary>
        public void SaveState(int frameId, IRollbackState gameState)
        {
            if (gameState == null) return;

            // Dispara o contrato genérico do White Label para extrair os bytes do estado do jogo (TCG ou Action)
            byte[] snapshotData = gameState.CaptureSnapshot();

            if (snapshotData == null || snapshotData.Length == 0) return;

            // Armazena o frame de snapshot na linha do tempo
            _snapshotHistory[frameId] = new RollbackSnapshotFrame(frameId, snapshotData);

            // Gerenciamento Inteligente de Memória: Remove os snapshots muito antigos que saíram da janela de Rollback
            if (_snapshotHistory.Count > _maxHistorySize)
            {
                int frameToRemove = frameId - _maxHistorySize;
                _snapshotHistory.Remove(frameToRemove);
            }
        }

        /// <summary>
        /// Força o jogo a ler uma foto armazenada do passado e reescrever sua memória lógica de volta para aquele instante.
        /// </summary>
        public bool LoadState(int frameId, IRollbackState gameState)
        {
            if (gameState == null) return false;

            // Busca a foto correspondente ao frame solicitado na nossa linha do tempo
            if (_snapshotHistory.TryGetValue(frameId, out RollbackSnapshotFrame frame))
            {
                // Dispara a reconstrução determinística do estado do jogo no passado
                gameState.RestoreSnapshot(frame.snapshotData);
                return true;
            }

            UnityEngine.Debug.LogWarning($"[StateManager] Falha crítica de sincronismo: O Snapshot do Frame {frameId} não foi encontrado no buffer histórico!");
            return false;
        }

        /// <summary>
        /// Verifica se a engine possui o snapshot de um determinado quadro armazenado na memória.
        /// </summary>
        public bool HasSnapshotForFrame(int frameId)
        {
            return _snapshotHistory.ContainsKey(frameId);
        }

        public void Clear()
        {
            _snapshotHistory.Clear();
        }
    }
}
