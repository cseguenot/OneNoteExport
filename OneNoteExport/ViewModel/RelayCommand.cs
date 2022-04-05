using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace OneNoteExport.ViewModel
{
   /// <summary>
   /// Classe de commande générique implémentant ICommand
   /// </summary>
   /// <typeparam name="T"></typeparam>
   public class RelayCommand<T> : ICommand
   {
      // Délégués exécutés par les méthodes Execute et CanExecute
      private readonly Action<T> _execute;
      private readonly Predicate<T> _canExecute;

      // Constructeur recevant la méthode à exécuter lors de l'appel à Execute
      public RelayCommand(Action<T> execute) : this(execute, null)
      {
      }

      // Constructeur recevant les méthodes à exécuter lors de l'appel à
      // Execute et CanExecute 
      public RelayCommand(Action<T> execute, Predicate<T> canExecute)
      {
         if (execute == null) throw new ArgumentNullException("execute");
         _execute = execute;
         _canExecute = canExecute;
      }

      #region Implémentation de l'interface ICommand

      // Evènement déclenché quand des changements affectent les conditions d’exécution
      // de la commande (clics de souris ou frappes clavier)
      // La logique associée à cet evt est gérée en interne par la classe CommandManager
      public event EventHandler CanExecuteChanged
      {
         add
         {
            if (_canExecute != null)
               CommandManager.RequerySuggested += value;
         }
         remove
         {
            if (_canExecute != null)
               CommandManager.RequerySuggested -= value;
         }
      }

      // Logique du traitement exécuté par la commande
      public void Execute(object parameter)
      {
         _execute((T)parameter);
      }

      // Définit les conditions dans lesquelles la commande peut être exécutée ou non,
      // ce qui impacte l'état d'activation des contrôles liés à la commande
      public bool CanExecute(object parameter)
      {
         if (_canExecute == null)
            return true;

         if (parameter == null && typeof(T).IsValueType)
            return _canExecute(default(T));

         return _canExecute((T)parameter);
      }
      #endregion
   }
}
