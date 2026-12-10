using IDE.Preferences;

namespace IDE.Helper
{
    public static class Functions
    {

        #region Various Methods
        public static int Map(int value, int inMin, int inMax, int outMin, int outMax)
        {
            return (value - inMin) * (outMax - outMin) / (inMax - inMin) + outMin;
        }

        public static Type ConvertToType(string source)
        {
            if (SystemPreferences.DataTypes.Contains(source))
            {
                return Type.GetType(source);
            }

            if (SystemPreferences.UserDefineDataTypes.Contains(source))
            {
                return Type.GetType(source);
            }

            return null;
        }
        #endregion


    }
}
