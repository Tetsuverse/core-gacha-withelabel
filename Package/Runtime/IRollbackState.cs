using System;

namespace Tetsuverse.Gacha.Network
{
    /// <summary>
    /// Contrato de Estado Agnóstico de Gênero. 
    /// Qualquer jogo (TCG, Action RPG, Idle) deve implementar esta interface para permitir 
    /// que o motor White Label salve e restaure fotos da memória histórica (Snapshots) durante o Rollback.
    /// </summary>
    public interface IRollbackState
    {
        /// <summary>
        /// Captura o estado atual completo do jogo e o transforma em um array de bytes puro e determinístico.
        /// </summary>
        /// <returns>O array de bytes que representa a "foto" daquele frame específico.</returns>
        byte[] CaptureSnapshot();

        /// <summary>
        /// Recebe um array de bytes do passado histórico e força o jogo a restaurar e reconstruir 
        /// o seu estado lógico idêntico ao momento em que a foto foi tirada.
        /// </summary>
        /// <param name="snapshotData">Os dados brutos de memória do frame a ser restaurado.</param>
        void RestoreSnapshot(byte[] snapshotData);
    }

    /// <summary>
    /// Estrutura interna que o motor White Label usará para organizar as fotos de memória na linha do tempo.
    /// </summary>
    [Serializable]
    public struct RollbackSnapshotFrame
    {
        public int frameId;
        public byte[] snapshotData; // O estado puramente serializado em bytes

        public RollbackSnapshotFrame(int frame, byte[] data)
        {
            this.frameId = frame;
            this.snapshotData = data ?? throw new ArgumentNullException(nameof(data));
        }
    }
}
