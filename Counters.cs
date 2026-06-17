using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JTGuard.Database.ModelsEvents
{
    public class TimerWorldandPlayer
    {
        public int WorldID { get; set; }
        public int LayerID { get; set; }
    }
    public class SFortressWarCounter
    {
        public string CharName { get; set; }
        public string GuildName { get; set; }
        public string UnionName { get; set; }
        public int WorldID { get; set; }
        public int Kill { get; set; }
    };
}
