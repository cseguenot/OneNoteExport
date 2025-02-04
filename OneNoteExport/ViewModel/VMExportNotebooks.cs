using Microsoft.Office.Interop.OneNote;
using OneNoteExport.Model;
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Input;

namespace OneNoteExport.ViewModel
{
	public class VMExportNotebooks : ValidatableBase
	{
		private Stopwatch _stopwatch;
		private string _exportDir;

		#region Propriétés

		public Notebook[]? AllNotebooks { get; }

		// Indique si l'exportation est en cours
		private bool? _workInProgress;
		public bool? WorkInProgress
		{
			get { return _workInProgress; }
			private set { SetProperty(ref _workInProgress, value); }
		}

		// Durée du traitement
		private double _execTime;
		public double ExecutionTime
		{
			get { return _execTime; }
			private set { SetProperty(ref _execTime, value); }
		}

		// Nombre de pages exportées
		private int _exportedPagesCount;
		public int ExportedPagesCount
		{
			get { return _exportedPagesCount; }
			private set { SetProperty(ref _exportedPagesCount, value); }
		}

		// Nombre 'erreurs's
		private int _errorsCount;
		public int ErrorsCount
		{
			get { return _errorsCount; }
			private set { SetProperty(ref _errorsCount, value); }
		}

		// Nombre de sections exportées
		private int _exportedSectionsCount;
		public int ExportedSectionsCount
		{
			get { return _exportedSectionsCount; }
			private set { SetProperty(ref _exportedSectionsCount, value); }
		}
		#endregion

		// Commandes
		public ICommand CmdExport { get; }
		public ICommand CmdResetProgress { get; }

		// Constructeur
		public VMExportNotebooks()
		{
			Application oneNoteApp = new();
			AllNotebooks = OneNoteDAL.GetNotebooks(oneNoteApp);
			Marshal.FinalReleaseComObject(oneNoteApp);

			_stopwatch = new Stopwatch();
			_exportDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "OneNoteExport");

			CmdExport = new RelayCommand<Notebook>(ExportNotebook);
			CmdResetProgress = new RelayCommand<object>(o => WorkInProgress = null);
		}

		// Méthodes privées
		private void ExportNotebook(Notebook notebook)
		{
			//ValidateAll();			

			SetProgressStatus(true);
			Task.Factory.StartNew(() => Export(notebook))
					.ContinueWith(
						task => SetProgressStatus(false),
						System.Threading.CancellationToken.None,
						TaskContinuationOptions.None,
						TaskScheduler.FromCurrentSynchronizationContext());
		}

		// Gère le chronomètre et le statut du traitement
		private void SetProgressStatus(bool value)
		{
			if (value)
			{
				_stopwatch.Start();
				WorkInProgress = true;
			}
			else
			{
				WorkInProgress = false;
				_stopwatch.Stop();
				ExecutionTime = _stopwatch.Elapsed.TotalSeconds;
			}
		}

		private void Export(Notebook notebook)
		{
			Application oneNoteApp = new();

			if (notebook != null)
			{
				ExportSingleNotebook(notebook);
			}
			else if (AllNotebooks != null)
			{
				foreach (var nb in AllNotebooks)
					ExportSingleNotebook(nb);
			}

			Marshal.FinalReleaseComObject(oneNoteApp);

			void ExportSingleNotebook(Notebook notebook)
			{
				int sectionsCnt, exportedCnt, errorsCnt;
				(sectionsCnt, exportedCnt, errorsCnt) = OneNoteDAL.ExportNotebook(oneNoteApp, notebook.ID, _exportDir);
				ExportedSectionsCount += sectionsCnt;
				ExportedPagesCount += exportedCnt;
				ErrorsCount += errorsCnt;
			}
		}
	}
}
