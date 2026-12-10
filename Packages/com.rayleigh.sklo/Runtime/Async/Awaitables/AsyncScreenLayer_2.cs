// Generated from Runtime/Async/Tasks/AsyncScreenLayer_2.cs by Tools/sync-flavours.sh.
// Edit that file and rerun the script instead of this one.

using System;
using Rayleigh.Sklo.LayerViews;

namespace Rayleigh.Sklo.Async.Awaitables
{
    public abstract class AsyncScreenLayer<TLayer, TView> : AsyncScreenLayer
        where TLayer : AsyncScreenLayer<TLayer, TView>, new()
        where TView : ScreenLayerView<TView, TLayer>
    {
        internal override Type ViewType => typeof(TView);
        protected new TView View => (TView)base.View;
    }
}
