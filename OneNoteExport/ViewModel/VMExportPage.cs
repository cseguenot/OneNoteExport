using Microsoft.Office.Interop.OneNote;
using OneNoteExport.Model;
using System;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Input;

namespace OneNoteExport.ViewModel
{
	public class VMExportPage : ValidatableBase
	{
		private string _pageName;
		[Required]
		public string PageName
		{
			get { return _pageName; }
			set
			{
				ValidateProperty(value);
				_pageName = value;
			}
		}

		// Résultat de l'exportation
		private bool? _success;
		public bool? Success
		{
			get { return _success; }
			set { SetProperty(ref _success, value); }
		}

		private string _errorMessage;
		public string ErrorMessage
		{
			get { return _errorMessage; }
			set { SetProperty(ref _errorMessage, value); }
		}


		// Commande
		public ICommand CmdExport { get; }
		public ICommand CmdResetResult { get; }

		// Constructeur
		public VMExportPage()
		{
			_pageName = string.Empty;
			_errorMessage = string.Empty;
			CmdExport = new RelayCommand<object>(o => ExportPage());
			CmdResetResult = new RelayCommand<object>(o => Success = null);
		}

		private void ExportPage()
		{
			ValidateAll();
			Application oneNoteApp = new();
			string exportDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "OneNoteExport");

			try
			{
				// Récupère les infos de la page nécessaires à son exportation
				PageInfos infos = OneNoteDAL.GetPageInfosFromTitle(oneNoteApp, PageName);
				
				// Exporte le contenu de la page
				OneNoteDAL.ExportPage(oneNoteApp, exportDir, infos);

				Success = true;
			}
			catch (ArgumentException)
			{
				ErrorMessage = "Page introuvable.";
				Success = false;
			}
			catch (Exception)
			{
				ErrorMessage = "Cette page n'a pas pu être exportée correctement.";
				Success = false;
			}

			Marshal.FinalReleaseComObject(oneNoteApp);
		}
	}
}
