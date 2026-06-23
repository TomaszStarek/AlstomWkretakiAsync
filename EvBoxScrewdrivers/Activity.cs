using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EvBoxScrewdrivers
{
    public class Activity
    {
        public string Name { get; set; }
        public int CountOfScrews { get; set; }
        public int AnleMin { get; set; }
        public int Preset { get; set; }
        public bool SentInJems {get; set; } = false;
        public bool? MessageDisplay { get; set; } = false; // Nowa właściwość
    }

    //public class Activities : IEnumerable<Activitie>
    //{
    //    public List<Activitie> ListOfActivitives { get; set; }

    //    public IEnumerator<Activitie> GetEnumerator()
    //    {
    //        return ListOfActivitives.GetEnumerator();
    //    }

    //    IEnumerator IEnumerable.GetEnumerator()
    //    {
    //        return ListOfActivitives.GetEnumerator();
    //    }
    //}



}
