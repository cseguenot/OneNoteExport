using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Serialization;
using System.Xml.Xsl;
using Microsoft.Office.Interop.OneNote;

namespace OneNoteExport.Model
{
	internal class OneNoteDAL
	{
		public const string IMG_DIR_NAME = "_images";
		private Application _oneNoteApp;

		// Constructeur
		public OneNoteDAL()
		{
			_oneNoteApp = new Application();
		}

		#region méthodes publiques

		// Obtient la liste des blocs-notes
		public Notebook[]? GetNotebooks()
		{
			XmlSerializer deserializer = new XmlSerializer(typeof(NotebooksColl));

			_oneNoteApp.GetHierarchy(null, HierarchyScope.hsNotebooks, out string strXML);
			return XMLDeserialize<NotebooksColl>(strXML)?.Notebooks;
		}

		// Obtient le bloc-notes correspondant à l'ID passé en paramètre
		public Notebook? GetNotebook(string Id)
		{
			return GetNotebooks()?.FirstOrDefault(n => n.ID == Id);
		}

		// Obtient la structure du bloc-notes dont l'id est passé en paramètre
		// (noms et caratéristiques des groupes de sections, sections et éventuellement pages)
		public Notebook? GetNotebookStructure(string id, bool includePages = false)
		{
			_oneNoteApp.GetHierarchy(id, includePages ? HierarchyScope.hsPages : HierarchyScope.hsSections, out string strXML);

			return XMLDeserialize<Notebook>(strXML);
		}

		/// <summary>
		/// Exporte le contenu complet d'un bloc-notes en créant une arborescence de dossiers pour le bloc-notes,
		/// ses groupes de sections et ses sections. Chaque page génère un fichier Markdown.
		/// Les images sont stockées dans des sous-dossier _images de chaque section.
		/// </summary>
		/// <param name="id">id du bloc-notes</param>
		/// <param name="exportDirPath">Chemin complet du dossier d'exportation (un sous-dossier sera créé pour le bloc-notes)</param>
		/// <returns>Nombre de pages exportées</returns>
		public (int sectionsCnt, int pagesCnt) ExportNotebook(string id, string exportDirPath)
		{
			// récupère la structure du bloc-notes
			Notebook notebook = GetNotebookStructure(id, true);
			if (notebook == null) return (0, 0);

			int exportedSectionssCount = 0, exportedPagesCount = 0;

			// Exporte les pages des sections hors groupe s'il y en a
			if (notebook.Sections != null)
				ExportSections(notebook.Sections);

			// Exporte les pages des sections de chaque groupe
			if (notebook.SectionGroups != null)
			{
				foreach (SectionGroup group in notebook.SectionGroups)
				{
					ExportSections(group.Sections, group.name);
				}
			}

			// Méthode locale pour exporter les pages d'un ensemble de sections dans un dossier
			void ExportSections(Section[] sections, string groupName = "")
			{
				foreach (Section section in sections)
				{
					if (section.isInRecycleBin || section.Pages == null) continue;

					// Crée les sous-dossiers pour le groupe, la section et les images, sans espaces
					string subdirPath = Path.Combine(notebook.name, groupName, section.name, IMG_DIR_NAME).Replace(' ', '_');
					Directory.CreateDirectory(Path.Combine(exportDirPath, subdirPath));

					exportedSectionssCount++;
					string parentPageName = string.Empty;
					foreach (Page page in section.Pages)
					{
						if (page.isInRecycleBin) continue;

						// On préfixe le nom d'une sous-page par celui de sa parente pour ne pas perdre le lien 
						string prefix = string.Empty;
						if (int.TryParse(page.pageLevel, out int level) && level > 1)
							prefix = parentPageName + "-";
						else
							parentPageName = page.name;

						// On exporte la page en fichier Markdown
						ExportPage(page.ID, Path.Combine(exportDirPath, notebook.name.Replace(' ', '_')),
										Path.Combine(groupName, section.name).Replace(' ', '_'), prefix);
						exportedPagesCount++;
					}
				}
			}

			return (exportedSectionssCount, exportedPagesCount);
		}

		/// <summary>
		/// Exporte une page identifiée par son Id dans un fichier Markdown du nom de la page,
		/// dans le dossier spécifié via les chemins du bloc-notes et de la section.
		/// </summary>
		/// <param name="pageId">id de la page</param>
		/// <param name="notebookDir">dossier d'exportation du bloc-notes (finit par le nom du bloc-notes)</param>
		/// <param name="sectionDir">chemin relatif du dossier de la section dans celui du bloc-notes (ex: Dev\Bdd)</param>
		/// <param name="fileNamePrefix">préfixe à ajouter au nom du fichier (optionnel)</param>
		/// <returns>True si la page a bien été exportée</returns>
		public bool ExportPage(string pageId, string notebookDir, string sectionDir = "", string fileNamePrefix = "")
		{
			try
			{
				_oneNoteApp.GetPageContent(pageId, out string strXML, PageInfo.piAll);
				var page = XMLDeserialize<Page>(strXML);
				if (page == null) return false;
				PageToMarkdownHelper.ExportPageToMarkdown(page, notebookDir, sectionDir, IMG_DIR_NAME, fileNamePrefix);
			}
			catch (System.Runtime.InteropServices.COMException)
			{
				// Si la page n'existe pas, on ne va pas plus loin
				return false;
			}

			return true;
		}

		#endregion

		#region Méthodes privées
		// Désérialise le flux xml passé en paramètre en classe de type T
		private static T? XMLDeserialize<T>(string input)
		{
			XmlSerializer deserializer = new XmlSerializer(typeof(T));
			using (var sr = new StringReader(input))
			{
				return (T?)deserializer.Deserialize(sr);
			}
		}

		#endregion
	}
}
