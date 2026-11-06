using System;
using UnityEngine;

namespace Tetsuverse.Gacha.Network
{
    public class RollbackKernel
    {
        private readonly RollbackInputBuffer _inputBuffer;
        private readonly RollbackStateManager _stateManager;
        private readonly NetworkPredictor _predictor;

        private int _currentVerifiedFrame; // O último frame em que ambos os inputs reais foram confirmados
        private int _localSimulatedFrame;  // O frame em que o jogador local se encontra visualmente na tela

        public int LocalSimulatedFrame => _localSimulatedFrame;
        public int CurrentVerifiedFrame => _currentVerifiedFrame;

        public RollbackKernel(int maxBufferSize = 120)
        {
            _inputBuffer = new RollbackInputBuffer(maxBufferSize);
            _stateManager = new RollbackStateManager(maxBufferSize);
            _predictor = new NetworkPredictor();

            ResetKernel();
        }

        public void ResetKernel()
        {
            _inputBuffer.Clear();
            _stateManager.Clear();
            _predictor.Reset();
            _currentVerifiedFrame = 0;
            _localSimulatedFrame = 0;
        }

        /// <summary>
        /// Insere o input real recebido da rede (local ou remoto) e verifica se houve erro de previsão 
        /// na simulação local, disparando a esteira de Rollback caso necessário.
        /// </summary>
        /// <param name="frameId">O frame em que a ação ocorreu.</param>
        /// <param name="playerId">O ID do jogador (1 ou 2).</param>
        /// <param name="realInput">Os bytes puros da ação.</param>
        /// <param name="gameState">A instância do jogo atual que implementa a interface do motor.</param>
        /// <param name="executeFrameCallback">A função do jogo que processa inputs (Action com frame, p1Bytes, p2Bytes).</param>
        public void ReceiveInput(int frameId, byte playerId, byte[] realInput, IRollbackState gameState, Action<int, byte[], byte[]> executeFrameCallback)
        {
            if (gameState == null || executeFrameCallback == null || realInput == null) return;

            // 1. Armazena o input real recebido no buffer histórico
            _inputBuffer.AddInput(frameId, playerId, realInput);
            _predictor.UpdateLastRealInput(playerId, realInput);

            // 2. Se o input que chegou é de um frame do passado que já havíamos simulado por previsão
            if (frameId < _localSimulatedFrame)
            {
                _inputBuffer.TryGetFrameInputs(frameId, out GameInputFrame historicalFrame);
                
                // Pega a previsão que havíamos gerado naquele frame específico do passado
                byte[] predictedInput = (playerId == 1) ? _predictor.PredictInput(1) : _predictor.PredictInput(2);

                // Compara binariamente se a previsão da IA estava errada
                if (!_predictor.IsPredictionCorrect(predictedInput, realInput))
                {
                    Debug.Log($"<color=red>[Rollback] Desincronização detectada no Frame {frameId}! Iniciando rebobinamento temporal...</color>");
                    
                    // A MÁGICA DO ROLLBACK:
                    // 1. Busca o snapshot de memória estável antes do erro acontecer (Frame - 1)
                    int safeFrame = frameId - 1;
                    if (_stateManager.LoadState(safeFrame, gameState))
                    {
                        // 2. Re-simula em altíssima velocidade todos os frames a partir do ponto seguro até o presente
                        for (int f = frameId; f < _localSimulatedFrame; f++)
                        {
                            _inputBuffer.TryGetFrameInputs(f, out GameInputFrame rerunFrame);
                            
                            // Garante que se o input do oponente ainda estiver ausente nos frames seguintes, a previsão assume
                            byte[] p1 = rerunFrame.player1InputData ?? _predictor.PredictInput(1);
                            byte[] p2 = rerunFrame.player2InputData ?? _predictor.PredictInput(2);

                            // Força o jogo a reprocessar a matemática silenciosamente
                            executeFrameCallback.Invoke(f, p1, p2);
                            
                            // Tira uma nova foto estável da memória após corrigir o frame
                            _stateManager.SaveState(f, gameState);
                        }
                        Debug.Log($"<color=lime>[Rollback] Sincronismo restaurado com sucesso! Rebobinado até o Frame {_localSimulatedFrame}.</color>");
                    }
                }
            }

            // Atualiza a marcação do último frame 100% verificado por ambas as partes
            UpdateVerifiedFrameCounter();
        }

        /// <summary>
        /// Avança o relógio local da partida em 1 frame, gerando previsões caso os dados do adversário atrasem.
        /// </summary>
        public void AdvanceLocalFrame(IRollbackState gameState, byte localPlayerId, byte[] localInput, Action<int, byte[], byte[]> executeFrameCallback)
        {
            if (gameState == null || executeFrameCallback == null) return;

            // 1. Registra o input do jogador local neste frame
            _inputBuffer.AddInput(_localSimulatedFrame, localPlayerId, localInput);
            _predictor.UpdateLastRealInput(localPlayerId, localInput);

            // 2. Busca ou Preve o input do oponente caso o pacote dele esteja atrasado na internet
            _inputBuffer.TryGetFrameInputs(_localSimulatedFrame, out GameInputFrame currentFrame);
            byte[] p1Input = currentFrame.player1InputData ?? _predictor.PredictInput(1);
            byte[] p2Input = currentFrame.player2InputData ?? _predictor.PredictInput(2);

            // 3. Tira uma foto da memória do jogo ANTES de executar o frame (ponto seguro de restauração)
            _stateManager.SaveState(_localSimulatedFrame, gameState);

            // 4. Executa a lógica de gameplay da rodada
            executeFrameCallback.Invoke(_localSimulatedFrame, p1Input, p2Input);

            // Avança o frame simulado local
            _localSimulatedFrame = checked(_localSimulatedFrame + 1);
        }

        private void UpdateVerifiedFrameCounter()
        {
            int frameToCheck = _currentVerifiedFrame;
            while (true)
            {
                if (_inputBuffer.TryGetFrameInputs(frameToCheck, out GameInputFrame frame))
                {
                    if (frame.player1InputData != null && frame.player2InputData != null)
                    {
                        _currentVerifiedFrame = frameToCheck;
                        frameToCheck++;
                        continue;
                    }
                }
                break;
            }
        }
    }
}

