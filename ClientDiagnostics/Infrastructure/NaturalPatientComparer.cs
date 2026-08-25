using System.Runtime.InteropServices;
using System.Collections;
using System.Collections.Generic;
using Diagnostics.Shared.AuthDto;

namespace ClientDiagnostics.Infrastructure
{
    public class NaturalPatientComparer : IComparer
    {
        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int StrCmpLogicalW(string x, string y);

        public int Compare(object? x, object? y)
        {
            if (x is PatientLookupDto p1 && y is PatientLookupDto p2)
            {
                return StrCmpLogicalW(p1.CardNumber, p2.CardNumber);
            }
            return 0;
        }
    }
}
