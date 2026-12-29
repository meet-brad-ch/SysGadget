namespace SysGadget.Core
{
    /// <summary>What kind of display adapter the Windows graphics kernel says an adapter is (D3DKMT_ADAPTERTYPE).</summary>
    public sealed class GpuAdapterType
    {
        private const uint IndirectDisplayFlag = 1u << 6; // IndirectDisplayDevice in d3dkmthk.h

        /// <summary>Creates the type.</summary>
        /// <param name="flags">The value of D3DKMT_ADAPTERTYPE.</param>
        public GpuAdapterType(uint flags)
        {
            IsIndirectDisplay = (flags & IndirectDisplayFlag) != 0;
        }

        /// <summary>
        /// Whether the adapter only carries a virtual or USB monitor. DXGI lists such an adapter with the
        /// name and memory of the GPU that draws for it, so it looks like a second card.
        /// </summary>
        public bool IsIndirectDisplay { get; }
    }
}
