using OneNoteExport.Model;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace OneNoteExport.ViewModel
{
	public class VMExportPage : ValidatableBase
	{
		private OneNoteDAL _dal;
		private const string EXPORT_DIR_PATH = @"D:\csegu\Temp\ExportOneNote\";

		// Dossier général d'exportation
		private string _exportDir;
		[Required]
		public string ExportDir
		{
			get { return _exportDir; }
			set
			{
				ValidateProperty(value);
				_exportDir = value;
			}
		}

		// Id de la page
		private string _pageId;
		[Required]
		public string PageId
		{
			get { return _pageId; }
			set
			{
				ValidateProperty(value);
				_pageId = value;
			}
		}

		// Résultat de l'exportation
		private bool? _success;
		public bool? Success
		{
			get { return _success; }
			set { SetProperty(ref _success, value); }
		}


		// Commande
		public ICommand CmdExport { get; }
		public ICommand CmdResetResult { get; }

		// Constructeur
		public VMExportPage()
		{
			_exportDir = EXPORT_DIR_PATH;
			_pageId = "{5D826860-DBD7-0E19-105D-77F83BE72658}{1}{E19516229484669365557320178350932260101162811}";
			_dal = new OneNoteDAL();
			CmdExport = new RelayCommand<object>(o => ExportPage());
			CmdResetResult = new RelayCommand<object>(o => Success = null);
		}

		private void ExportPage()
		{
			ValidateAll();

			// Crée un sous-dossier pour les images
			// (pour respecter la même arborescence que dans une exportation de bloc-note complet)
			Directory.CreateDirectory(Path.Combine(ExportDir, OneNoteDAL.IMG_DIR_NAME));

			Success = _dal.ExportPage(PageId, ExportDir);
		}

	}
}
