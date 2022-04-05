using OneNoteExport.Model;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace OneNoteExport.ViewModel
{
	public class VMExportNotebooks : ValidatableBase
	{
		private OneNoteDAL _dal;
		private Stopwatch _stopwatch;
		private const string EXPORT_DIR_PATH = @"D:\csegu\Temp\ExportOneNote\";

		#region Propriétés

		public Notebook[]? MyNotebooks { get; }

		// Dossier général d'exportation
		private string _exportDir;
		[ExistingDirectory]
		public string ExportDir
		{
			get { return _exportDir; }
			set
			{
				ValidateProperty(value);
				_exportDir = value;
			}
		}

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
			_dal = new OneNoteDAL();
			_stopwatch = new Stopwatch();
			_exportDir = EXPORT_DIR_PATH;

			MyNotebooks = _dal.GetNotebooks();
			CmdExport = new RelayCommand<Notebook>(ExportNotebook);
			CmdResetProgress = new RelayCommand<object>(o => WorkInProgress = null);
		}

		// Méthodes privées
		private void ExportNotebook(Notebook notebook)
		{
			ValidateAll();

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
			if (notebook != null)
			{
				ExportSingleNotebook(notebook);
			}
			else if (MyNotebooks != null)
			{
				foreach (var nb in MyNotebooks)
					ExportSingleNotebook(nb);
			}

			void ExportSingleNotebook(Notebook notebook)
			{
				int sectionsCnt, pagesCnt;
				(sectionsCnt, pagesCnt) = _dal.ExportNotebook(notebook.ID, ExportDir);
				ExportedSectionsCount += sectionsCnt;
				ExportedPagesCount += pagesCnt;
			}
		}
	}
}
