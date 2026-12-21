using System;
using System.Linq;
using System.Windows.Forms;
using System.Globalization;
using System.Collections.Generic;

// Canonical lengths stay in metres (millimetres for custom reference sizes).
// Keep the exact value alongside the rounded editable string until the user types.
public sealed class Measurements {
    sealed class Measure {
        public string Name,Exact,Display;
        public decimal Factor;
    }
    readonly Dictionary<TextBox,Measure> items=new Dictionary<TextBox,Measure>();
    public bool Inches {get;private set;}
    public string Unit {get{return Inches?"in":"m";}}
    public string Length(double metres){return (metres/(Inches?.0254:1)).ToString("0.###",CultureInfo.InvariantCulture);}
    public string Small(double metres){return (Inches?Length(metres)+" in":(metres*1000).ToString("0.##",CultureInfo.InvariantCulture)+" mm");}
    public void Register(params TextBox[] boxes){
        foreach(var box in boxes)items.Add(box,new Measure{Name=box.AccessibleName,Factor=box.AccessibleName.EndsWith("(mm)")?25.4m:.0254m});
    }
    static string ConvertValues(string value,decimal factor,bool toInches){
        var parts=value.Split(new[]{' ',';','\t'},StringSplitOptions.RemoveEmptyEntries);
        for(int i=0;i<parts.Length;i++){
            decimal x;
            if(!decimal.TryParse(parts[i].Replace(',','.'),NumberStyles.AllowLeadingSign|NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out x) || x>1000000 || x< -1000000)
                return value;
            parts[i]=(toInches?x/factor:x*factor).ToString(toInches?"0.####":"0.############",CultureInfo.InvariantCulture);
        }
        return string.Join(" ",parts);
    }
    public string Get(TextBox box){
        Measure m;
        if(!items.TryGetValue(box,out m) || !Inches)return box.Text;
        return box.Text==m.Display?m.Exact:ConvertValues(box.Text,m.Factor,false);
    }
    public void Set(TextBox box,string canonical){
        Measure m;
        if(!items.TryGetValue(box,out m)){box.Text=canonical;return;}
        m.Exact=canonical;
        m.Display=Inches?ConvertValues(canonical,m.Factor,true):canonical;
        box.Text=m.Display;
    }
    public void Switch(bool inches){
        if(Inches==inches)return;
        var old=items.Keys.ToDictionary(t=>t,t=>Get(t));
        Inches=inches;
        foreach(var kv in items){
            var t=kv.Key;string name=kv.Value.Name;
            t.AccessibleName=inches?name.Replace("(m)","(in)").Replace("(mm)","(in)"):name;
            UI.Group(t).Controls.OfType<Label>().Single().Text=t.AccessibleName;
            Set(t,old[t]);
        }
    }
}
