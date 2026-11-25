using PZ.RxAvalonia.Reactive;
using System.Reactive;
using System.Reactive.Subjects;

namespace ES3CheatCryptr.Extensions;

internal static class UrsaExtensions
{
    public static T FormLabel<T>(this T control, string label) where T : Control
    {
        Uc.FormItem.SetLabel(control, label);
        return control;
    }
    public static T FormLabel<T>(this T control, Func<string> getter) where T : Control
    {
        control._set(static (c, v) =>
        {
            Uc.FormItem.SetLabel(c, v);
        }, getter);

        return control;
    }
    public static T FormRequired<T>(this T control, bool required) where T : Control
    {
        Uc.FormItem.SetIsRequired(control, required);
        return control;
    }


    public static Uc.NumericIntUpDown ValueEx(this Uc.NumericIntUpDown control, ISubject<int> subject)
    {
        var nbSubject = new NullableSubject<int>(subject);
        return control._set(Uc.NumericIntUpDown.ValueProperty, nbSubject);
    }
    public static Uc.NumericIntUpDown OnValueChanged(this Uc.NumericIntUpDown control, Action<int?> action)
    {
        return control._setEvent(
            (System.EventHandler<Uc.ValueChangedEventArgs<int>>)((s, e) => action(e.NewValue)),
            h => control.ValueChanged += h
        );
    }
}
