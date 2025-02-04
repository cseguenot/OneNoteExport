using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows;

namespace OneNoteExport.ViewModel
{
   // Convertisseur de booléen en curseur
   public class BoolToCursorConverter : IValueConverter
   {
      public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
      {
         if (value == null) return null;
         bool working = (bool)value;

         return working ?  Cursors.Wait : Cursors.Arrow;
      }

      public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
      {
         throw new NotImplementedException();
      }
   }

   public class BoolToVisibilityConverter : IValueConverter
   {
      public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
      {
         if (value == null) return null;

         Visibility res = Visibility.Visible;

         bool reverse = (parameter?.ToString() == "Reverse");
         if (reverse && (bool)value || !reverse && !(bool)value)
            res = Visibility.Hidden;

         return res;
      }

      public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
      {
         throw new NotImplementedException();
      }
   }

	public class IntegerToVisibilityConverter : IValueConverter
	{
		public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
		{
			if (value == null) return null;

			Visibility res = Visibility.Visible;

			bool reverse = (parameter?.ToString() == "Reverse");
			if (reverse && (int)value <= 0 || !reverse && (int)value > 0)
				res = Visibility.Hidden;

			return res;
		}

		public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
		{
			throw new NotImplementedException();
		}
	}
}
