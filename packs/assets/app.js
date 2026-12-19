(function () {
  'use strict';

  const LANG = window.PACKS_LANG === 'es' ? 'es' : 'en';
  const REPO = 'sleepyyhctrr/cromaleta';
  const CATALOG = window.CROMALETA_CATALOG || null;
  const PACK = window.CromaPack;
  const ROOT = new URL('.', document.baseURI).href;
  const PAGE_SLUG = typeof window.PACKS_PAGE_SLUG === 'string' ? window.PACKS_PAGE_SLUG : '';
  const IS_PACK_PAGE = PAGE_SLUG.length > 0;
  const $ = (selector, root) => (root || document).querySelector(selector);
  const $$ = (selector, root) => Array.from((root || document).querySelectorAll(selector));

  const STRINGS = {
    en: {
      skipToGallery: 'Skip to gallery',
      navGallery: 'Gallery',
      navHow: 'How it works',
      submitCta: 'Share a pack',
      heroEyebrow: 'Official launch packs · .cromapack sets',
      heroTitle: 'Folders with <span class="em">soul.</span>',
      heroLead: 'Official launch packs for Cromaleta, with community submissions open. Every icon is validated and rendered with the real app engine before it goes live. Download a <code>.cromapack</code>, import it and make Windows 10 or 11 feel like yours.',
      heroCtaPrimary: 'Explore the gallery',
      heroCtaSecondary: 'Create your pack',
      noteEngine: 'Validated by the real engine',
      noteFormat: 'JSON only · no executables',
      noteFree: 'Free & open source',
      stageTitle: 'My folders',
      stageFoot: 'Rendered with the real Cromaleta engine',
      heroAlt: 'Real Cromaleta folder icons from community packs',
      heroFloatA: '100% open source',
      heroFloatB: 'Bilingual EN · ES',
      statsPacks: 'Packs',
      statsDesigns: 'Designs',
      statsCategories: 'Categories',
      statsTelemetry: 'Tracking scripts',
      galleryEyebrow: 'The gallery',
      galleryTitle: 'Pick your next look.',
      gallerySub: 'Every preview below comes from the real engine, not an artist’s mockup. Filter by vibe, open a pack and download it straight into Cromaleta.',
      searchPlaceholder: 'Search packs, designs, authors…',
      searchLabel: 'Search packs',
      searchClear: 'Clear search',
      sortLabel: 'Sort',
      sortFeatured: 'Featured',
      sortVotes: 'Most voted',
      sortNewest: 'Newest',
      sortAz: 'A → Z',
      allCategory: 'All',
      resultCount: '{n} packs',
      resultCountOne: '1 pack',
      emptyTitle: 'No packs match that search',
      emptyText: 'Try another word or clear the filters.',
      emptyClear: 'Clear filters',
      categoryLabel: 'Filter by category',
      featuredKicker: 'Featured pack',
      by: 'by',
      official: 'Official',
      download: 'Download',
      downloadPack: 'Download .cromapack',
      viewDesigns: 'See {n} designs',
      viewDesignsOne: 'See 1 design',
      designsCount: '{n} designs',
      designsCountOne: '1 design',
      voteOnGithub: 'Vote on GitHub',
      voteHint: 'Opens the pack’s GitHub issue — react with 👍 to vote.',
      submitEyebrow: 'Community packs',
      proposalHint: 'If GitHub didn’t open, use Copy proposal and paste it into a new issue.',
      downloading: 'Download started: {name}',
      copied: 'Link copied to clipboard',
      copyFailed: 'Could not copy the link',
      sharePack: 'Copy link to this pack',
      close: 'Close',
      insidePack: 'Inside this pack',
      showingPartial: 'Showing {shown} of {total} designs. The pack includes all of them.',
      previewUnavailable: 'Preview not rendered',
      installTitle: 'How to install it',
      install1Title: 'Download the pack',
      install1Text: 'Save the .cromapack file. It is plain JSON — no installer, no scripts.',
      install2Title: 'Open Cromaleta',
      install2Text: 'Go to Presets in the sidebar (Library → Presets).',
      install3Title: 'Import & apply',
      install3Text: 'Click “Import pack”, choose the file, then apply any design to your folders.',
      getCromaleta: 'Get Cromaleta',
      howEyebrow: 'Three steps',
      howTitle: 'From the gallery to your desktop.',
      howLead: 'Cromaleta writes native Windows folder icons using a hidden .ico and desktop.ini inside each folder. No system files, no global registry, no background process.',
      howCta: 'Get Cromaleta',
      howNote: 'Free on Microsoft Store · Windows 10/11 x64',
      step1Title: 'Find a pack',
      step1Text: 'Browse real rendered previews, open the pack and check every design before downloading.',
      step2Title: 'Download the .cromapack',
      step2Text: 'One lightweight JSON file with your designs. Nothing executable, nothing hidden.',
      step3Title: 'Import it in Cromaleta',
      step3Text: 'Presets → Import pack, then apply the designs to your folders and undo whenever you like.',
      shareEyebrow: 'Made something?',
      shareTitle: 'Share it with everyone.',
      shareText: 'Export your presets from Cromaleta as a .cromapack and send it in. A maintainer validates and renders it with the real engine; once approved it lands in the gallery.',
      shareGuide: 'Feedback on GitHub',
      footerBlurb: 'Small open-source desktop tools that step aside when you’re done.',
      footerStore: 'Microsoft Store',
      footerSupport: 'Support on Ko-fi',
      footerLicense: 'MIT License',
      footerMade: 'Built with care by Nirela · 100% open source',
      submitTitle: 'Share your pack',
      submitIntro: 'Export your presets from Cromaleta (Presets → Export) and send the .cromapack file. We check it in your browser first, then you can share it through a GitHub issue.',
      submitStep1: 'Pack',
      submitStep2: 'Details',
      submitStep3: 'Publish',
      dropTitle: 'Drop your .cromapack here',
      dropHint: 'or click to browse · max 32 MB · 1–256 designs',
      fileReady: 'Pack ready',
      fileDesigns: '{n} designs detected',
      changeFile: 'Choose another file',
      continueBtn: 'Continue',
      backBtn: 'Back',
      fieldName: 'Pack name',
      fieldNamePh: 'e.g. Midnight Studio',
      fieldDescription: 'Description',
      fieldDescriptionPh: 'What is it for? What makes it special?',
      fieldCategory: 'Category',
      fieldTags: 'Tags',
      fieldTagsHint: 'Comma separated, up to 5',
      fieldTagsPh: 'dark, studio, minimal',
      fieldAuthor: 'Author',
      fieldAuthorPh: '@yourhandle or your studio name',
      metaRequired: 'Add a name, a short description and an author.',
      metaNameLong: 'Name must be 80 characters or fewer.',
      metaDescLong: 'Description must be 400 characters or fewer.',
      metaAuthorLong: 'Author must be 60 characters or fewer.',
      metaTagsLimit: 'Use up to 5 tags.',
      metaTagLong: 'Each tag must be 24 characters or fewer.',
      publishHeading: 'Ready to send',
      publishGuideTitle: 'One last step on GitHub',
      publishGuide: 'We’ll open a new GitHub issue with your details already filled in. Drag your .cromapack file into the text box (or attach it in a comment), then press “Submit new issue”. A maintainer reviews it with Cromaleta’s engine before it goes live.',
      copyProposal: 'Copy proposal',
      proposalCopied: 'Proposal copied',
      openGithub: 'Continue on GitHub',
      openGithubHint: 'Opens github.com in a new tab',
      feedbackLink: 'Questions or feedback? Open an issue on GitHub',
      fileTooBig: 'That file is larger than 32 MB.',
      fileReadError: 'Could not read that file.',
      fileTypeError: 'Choose a .cromapack file exported from Cromaleta.',
      packSummaryFile: 'File',
      packSummarySize: 'Size',
      packSummaryDesigns: 'Designs',
      heroProjects: 'Projects',
      heroPhotos: 'Photos',
      heroMusic: 'Music',
      heroCode: 'Code',
      heroArchive: 'Archive',
      heroTravel: 'Travel',
      catalogMissing: 'The gallery catalogue could not be loaded. Run the site build or refresh the page.',
      loadErrorTitle: 'The gallery is taking a nap',
      skipToPack: 'Skip to pack',
      savedChip: 'Saved',
      savePack: 'Save pack',
      savedPack: 'Saved',
      savedToast: 'Pack saved to your collection',
      unsavedToast: 'Pack removed from your collection',
      colorLabel: 'Color',
      colorAll: 'Any color',
      colorWarm: 'Warm tones',
      colorGreen: 'Greens',
      colorBlue: 'Blues',
      colorViolet: 'Violets',
      colorNeutral: 'Neutrals',
      backToGallery: 'Back to gallery',
      packDetailsTitle: 'Pack details',
      packCategory: 'Category',
      packAuthor: 'Author',
      packDesigns: 'Designs',
      packUpdated: 'Updated',
      packLicense: 'License',
      packVotes: 'Votes',
      explorerTitle: 'See it on your desktop',
      explorerSub: 'A quick mockup with the real rendered icons. Switch theme and size to see how the pack reads in Windows Explorer.',
      explorerDark: 'Dark',
      explorerLight: 'Light',
      explorerMedium: 'Medium',
      explorerLarge: 'Large',
      explorerDesktop: 'Desktop',
      explorerThemeLabel: 'Explorer theme',
      explorerSizeLabel: 'Icon size',
      relatedEyebrow: 'Keep exploring',
      relatedTitle: 'You might also like',
      aboutAppTitle: 'Made for Windows 11',
      aboutAppText: 'Cromaleta applies folder icons natively inside each folder (a hidden .ico and desktop.ini), with a real undo history. Free, open source and offline.',
      howPacksWork: 'How packs work',
      notFoundTitle: 'Pack not found',
      notFoundText: 'This pack does not exist or has been moved. Explore the gallery to find more designs.',
      notFoundCta: 'Explore the gallery',
      emptySavedTitle: 'No saved packs yet',
      emptySavedText: 'Tap the heart on any pack to keep it here for later.',
      heroStudy: 'Study',
      heroCreative: 'Creative',
      heroHome: 'Home',
      heroSeasons: 'Seasons',
      heroParty: 'Party',
      heroNature: 'Nature'
    },
    es: {
      skipToGallery: 'Saltar a la galería',
      navGallery: 'Galería',
      navHow: 'Cómo funciona',
      submitCta: 'Compartir un pack',
      heroEyebrow: 'Packs de lanzamiento oficiales · .cromapack sets',
      heroTitle: 'Carpetas con <span class="em">alma.</span>',
      heroLead: 'Packs de lanzamiento oficiales de Cromaleta, con envíos de la comunidad abiertos. Cada icono se valida y se renderiza con el motor real de la app antes de publicarse. Descarga un <code>.cromapack</code>, impórtalo y haz que tu Windows 10 u 11 se sienta tuyo.',
      heroCtaPrimary: 'Explorar la galería',
      heroCtaSecondary: 'Crear mi pack',
      noteEngine: 'Validado por el motor real',
      noteFormat: 'Solo JSON · sin ejecutables',
      noteFree: 'Gratis y open source',
      stageTitle: 'Mis carpetas',
      stageFoot: 'Renderizado con el motor real de Cromaleta',
      heroAlt: 'Iconos reales de carpetas de Cromaleta creados por la comunidad',
      heroFloatA: '100% open source',
      heroFloatB: 'Bilingüe ES · EN',
      statsPacks: 'Packs',
      statsDesigns: 'Diseños',
      statsCategories: 'Categorías',
      statsTelemetry: 'Scripts de rastreo',
      galleryEyebrow: 'La galería',
      galleryTitle: 'Elige tu próximo look.',
      gallerySub: 'Cada vista previa de abajo sale del motor real, no de un mockup. Filtra por estilo, abre un pack y descárgalo directamente para Cromaleta.',
      searchPlaceholder: 'Buscar packs, diseños, autores…',
      searchLabel: 'Buscar packs',
      searchClear: 'Limpiar búsqueda',
      sortLabel: 'Ordenar',
      sortFeatured: 'Destacados',
      sortVotes: 'Más votados',
      sortNewest: 'Más recientes',
      sortAz: 'A → Z',
      allCategory: 'Todos',
      resultCount: '{n} packs',
      resultCountOne: '1 pack',
      emptyTitle: 'Ningún pack coincide con esa búsqueda',
      emptyText: 'Prueba con otra palabra o limpia los filtros.',
      emptyClear: 'Limpiar filtros',
      categoryLabel: 'Filtrar por categoría',
      featuredKicker: 'Pack destacado',
      by: 'por',
      official: 'Oficial',
      download: 'Descargar',
      downloadPack: 'Descargar .cromapack',
      viewDesigns: 'Ver {n} diseños',
      viewDesignsOne: 'Ver 1 diseño',
      designsCount: '{n} diseños',
      designsCountOne: '1 diseño',
      voteOnGithub: 'Votar en GitHub',
      voteHint: 'Abre el issue del pack en GitHub: reacciona con 👍 para votar.',
      submitEyebrow: 'Packs de la comunidad',
      proposalHint: 'Si GitHub no se abrió, usa Copiar propuesta y pégala en un issue nuevo.',
      downloading: 'Descarga iniciada: {name}',
      copied: 'Enlace copiado al portapapeles',
      copyFailed: 'No se pudo copiar el enlace',
      sharePack: 'Copiar enlace de este pack',
      close: 'Cerrar',
      insidePack: 'Dentro del pack',
      showingPartial: 'Se muestran {shown} de {total} diseños. El pack los incluye todos.',
      previewUnavailable: 'Vista previa no renderizada',
      installTitle: 'Cómo instalarlo',
      install1Title: 'Descarga el pack',
      install1Text: 'Guarda el archivo .cromapack. Es JSON puro: sin instalador ni scripts.',
      install2Title: 'Abre Cromaleta',
      install2Text: 'Ve a Presets en la barra lateral (Biblioteca → Presets).',
      install3Title: 'Importa y aplica',
      install3Text: 'Pulsa «Importar pack», elige el archivo y aplica el diseño que quieras a tus carpetas.',
      getCromaleta: 'Conseguir Cromaleta',
      howEyebrow: 'Tres pasos',
      howTitle: 'De la galería a tu escritorio.',
      howLead: 'Cromaleta escribe iconos nativos de carpeta con un .ico oculto y desktop.ini dentro de cada carpeta. Sin archivos del sistema, sin registro global y sin procesos en segundo plano.',
      howCta: 'Conseguir Cromaleta',
      howNote: 'Gratis en Microsoft Store · Windows 10/11 x64',
      step1Title: 'Elige un pack',
      step1Text: 'Explora vistas previas reales, abre el pack y revisa cada diseño antes de descargarlo.',
      step2Title: 'Descarga el .cromapack',
      step2Text: 'Un único archivo JSON ligero con tus diseños. Nada ejecutable, nada oculto.',
      step3Title: 'Impórtalo en Cromaleta',
      step3Text: 'Presets → Importar pack, aplica los diseños a tus carpetas y deshaz cuando quieras.',
      shareEyebrow: '¿Has creado algo?',
      shareTitle: 'Compártelo con todo el mundo.',
      shareText: 'Exporta tus presets de Cromaleta como .cromapack y envíanoslo. Un mantenedor lo valida y lo renderiza con el motor real; cuando se aprueba, aparece en la galería.',
      shareGuide: 'Sugerencias en GitHub',
      footerBlurb: 'Pequeñas herramientas de escritorio open source que saben irse cuando terminas.',
      footerStore: 'Microsoft Store',
      footerSupport: 'Apoyar en Ko-fi',
      footerLicense: 'Licencia MIT',
      footerMade: 'Hecho con calma por Nirela · 100% open source',
      submitTitle: 'Comparte tu pack',
      submitIntro: 'Exporta tus presets de Cromaleta (Presets → Exportar) y envía el archivo .cromapack. Lo comprobamos primero en tu navegador y después puedes compartirlo mediante un issue de GitHub.',
      submitStep1: 'Pack',
      submitStep2: 'Detalles',
      submitStep3: 'Publicar',
      dropTitle: 'Arrastra tu .cromapack aquí',
      dropHint: 'o haz clic para elegir · máx. 32 MB · 1–256 diseños',
      fileReady: 'Pack listo',
      fileDesigns: '{n} diseños detectados',
      changeFile: 'Cambiar archivo',
      continueBtn: 'Continuar',
      backBtn: 'Atrás',
      fieldName: 'Nombre del pack',
      fieldNamePh: 'p. ej. Estudio medianoche',
      fieldDescription: 'Descripción',
      fieldDescriptionPh: '¿Para qué sirve? ¿Qué lo hace especial?',
      fieldCategory: 'Categoría',
      fieldTags: 'Etiquetas',
      fieldTagsHint: 'Separadas por comas, máx. 5',
      fieldTagsPh: 'oscuro, estudio, minimal',
      fieldAuthor: 'Autor',
      fieldAuthorPh: '@tuusuario o el nombre de tu estudio',
      metaRequired: 'Añade un nombre, una descripción breve y un autor.',
      metaNameLong: 'El nombre no puede superar los 80 caracteres.',
      metaDescLong: 'La descripción no puede superar los 400 caracteres.',
      metaAuthorLong: 'El autor no puede superar los 60 caracteres.',
      metaTagsLimit: 'Usa como máximo 5 etiquetas.',
      metaTagLong: 'Cada etiqueta debe tener 24 caracteres o menos.',
      publishHeading: 'Listo para enviar',
      publishGuideTitle: 'Un último paso en GitHub',
      publishGuide: 'Se abrirá un issue nuevo en GitHub con tus datos ya rellenos. Arrastra tu archivo .cromapack al cuadro de texto (o adjúntalo en un comentario) y pulsa «Submit new issue». Un mantenedor lo revisa con el motor de Cromaleta antes de publicarlo.',
      copyProposal: 'Copiar propuesta',
      proposalCopied: 'Propuesta copiada',
      openGithub: 'Continuar en GitHub',
      openGithubHint: 'Abre github.com en una pestaña nueva',
      feedbackLink: '¿Dudas o sugerencias? Abre un issue en GitHub',
      fileTooBig: 'El archivo supera los 32 MB.',
      fileReadError: 'No se pudo leer el archivo.',
      fileTypeError: 'Elige un archivo .cromapack exportado desde Cromaleta.',
      packSummaryFile: 'Archivo',
      packSummarySize: 'Tamaño',
      packSummaryDesigns: 'Diseños',
      heroProjects: 'Proyectos',
      heroPhotos: 'Fotos',
      heroMusic: 'Música',
      heroCode: 'Código',
      heroArchive: 'Archivo',
      heroTravel: 'Viajes',
      catalogMissing: 'No se pudo cargar el catálogo de la galería. Ejecuta la compilación del sitio o recarga la página.',
      loadErrorTitle: 'La galería se está echando una siesta',
      skipToPack: 'Saltar al pack',
      savedChip: 'Guardados',
      savePack: 'Guardar pack',
      savedPack: 'Guardado',
      savedToast: 'Pack guardado en tu colección',
      unsavedToast: 'Pack quitado de tu colección',
      colorLabel: 'Color',
      colorAll: 'Cualquier color',
      colorWarm: 'Cálidos',
      colorGreen: 'Verdes',
      colorBlue: 'Azules',
      colorViolet: 'Violetas',
      colorNeutral: 'Neutros',
      backToGallery: 'Volver a la galería',
      packDetailsTitle: 'Datos del pack',
      packCategory: 'Categoría',
      packAuthor: 'Autor',
      packDesigns: 'Diseños',
      packUpdated: 'Actualizado',
      packLicense: 'Licencia',
      packVotes: 'Votos',
      explorerTitle: 'Míralo en tu escritorio',
      explorerSub: 'Una vista rápida con los iconos reales renderizados. Cambia de tema y tamaño para ver cómo se lee el pack en el Explorador de Windows.',
      explorerDark: 'Oscuro',
      explorerLight: 'Claro',
      explorerMedium: 'Mediano',
      explorerLarge: 'Grande',
      explorerDesktop: 'Escritorio',
      explorerThemeLabel: 'Tema del Explorador',
      explorerSizeLabel: 'Tamaño del icono',
      relatedEyebrow: 'Sigue explorando',
      relatedTitle: 'También te puede gustar',
      aboutAppTitle: 'Hecho para Windows 11',
      aboutAppText: 'Cromaleta aplica los iconos de forma nativa en cada carpeta (un .ico oculto y desktop.ini), con historial de deshacer real. Gratis, open source y offline.',
      howPacksWork: 'Cómo funcionan los packs',
      notFoundTitle: 'Pack no encontrado',
      notFoundText: 'Este pack no existe o se ha movido. Explora la galería para encontrar más diseños.',
      notFoundCta: 'Explorar la galería',
      emptySavedTitle: 'Aún no has guardado packs',
      emptySavedText: 'Pulsa el corazón de cualquier pack para tenerlo aquí a mano.',
      heroStudy: 'Estudio',
      heroCreative: 'Creativo',
      heroHome: 'Hogar',
      heroSeasons: 'Estaciones',
      heroParty: 'Fiesta',
      heroNature: 'Naturaleza'
    }
  };

  const L = STRINGS[LANG];

  function t(key, vars) {
    let value = L[key] != null ? L[key] : key;
    if (vars) {
      for (const [name, replacement] of Object.entries(vars)) value = value.replaceAll('{' + name + '}', String(replacement));
    }
    return value;
  }

  function esc(value) {
    return String(value == null ? '' : value).replace(/[&<>"']/g, ch => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[ch]));
  }

  function normalize(value) {
    return String(value == null ? '' : value).normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLocaleLowerCase();
  }

  function formatNumber(value) {
    return new Intl.NumberFormat(LANG === 'es' ? 'es-ES' : 'en-US').format(Number(value) || 0);
  }

  const ICONS = {
    download: '<svg class="ico" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M12 3v12m0 0 4.5-4.5M12 15l-4.5-4.5M4 20h16"/></svg>',
    arrowRight: '<svg class="ico" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M5 12h14m-5.5-5.5L19 12l-5.5 5.5"/></svg>',
    arrowUpRight: '<svg class="ico" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M7 17 17 7M8 7h9v9"/></svg>',
    arrowDown: '<svg class="ico" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M12 5v14m0 0 5.5-5.5M12 19l-5.5-5.5"/></svg>',
    thumb: '<svg class="ico" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M7 10.5v9H4.8A1.8 1.8 0 0 1 3 17.7v-5.4a1.8 1.8 0 0 1 1.8-1.8H7Zm0 0 3.1-6.2A1.7 1.7 0 0 1 13.6 5l-.7 4.1h5a1.8 1.8 0 0 1 1.8 2.1l-1 5.7A2.3 2.3 0 0 1 16.4 19.5H7"/></svg>',
    share: '<svg class="ico" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="18" cy="5" r="2.6"/><circle cx="6" cy="12" r="2.6"/><circle cx="18" cy="19" r="2.6"/><path d="m8.3 10.7 7.4-4.3m0 11.2-7.4-4.3"/></svg>',
    close: '<svg class="ico" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" aria-hidden="true"><path d="M6 6l12 12M18 6 6 18"/></svg>',
    search: '<svg class="ico" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" aria-hidden="true"><circle cx="11" cy="11" r="6.5"/><path d="m16 16 4.5 4.5"/></svg>',
    spark: '<svg class="ico" viewBox="0 0 24 24" fill="currentColor" aria-hidden="true"><path d="M12 2.2c.6 5 2.8 7.2 7.8 7.8-5 .6-7.2 2.8-7.8 7.8-.6-5-2.8-7.2-7.8-7.8 5-.6 7.2-2.8 7.8-7.8Zm6.3 11.4c.3 2.3 1.3 3.3 3.6 3.6-2.3.3-3.3 1.3-3.6 3.6-.3-2.3-1.3-3.3-3.6-3.6 2.3-.3 3.3-1.3 3.6-3.6Z"/></svg>',
    upload: '<svg class="ico" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M12 16V4m0 0L7.5 8.5M12 4l4.5 4.5M4 16v2.5A1.5 1.5 0 0 0 5.5 20h13a1.5 1.5 0 0 0 1.5-1.5V16"/></svg>',
    check: '<svg class="ico" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="m5 12.5 4.5 4.5L19 7.5"/></svg>',
    box: '<svg class="ico" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="m12 3 8 4.5v9L12 21l-8-4.5v-9L12 3Zm0 0v9m8-4.5L12 12 4 7.5"/></svg>',
    copy: '<svg class="ico" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect x="9" y="9" width="11" height="11" rx="2.5"/><path d="M5.5 15H5a1.5 1.5 0 0 1-1.5-1.5V5A1.5 1.5 0 0 1 5 3.5h8.5A1.5 1.5 0 0 1 15 5v.5"/></svg>',
    heart: '<svg class="ico" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M12 20.4C3.8 15.2 3.2 9.2 6.2 6.6c2.1-1.8 4.8-1.2 5.8.9 1-2.1 3.7-2.7 5.8-.9 3 2.6 2.4 8.6-5.8 13.8Z"/></svg>',
    folder: '<svg class="ico" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round" aria-hidden="true"><path d="M3 19V5h7l3 3h8v11Z M3 11h18"/></svg>',
    arrowLeft: '<svg class="ico" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M19 12H5m5.5-5.5L5 12l5.5 5.5"/></svg>'
  };

  const HERO_PICKS = [
    { slug: 'kit-de-estudio', index: 0, key: 'heroStudy' },
    { slug: 'mesa-de-artista', index: 3, key: 'heroCreative' },
    { slug: 'cocina-y-recetas', index: 0, key: 'heroHome' },
    { slug: 'estaciones', index: 4, key: 'heroSeasons' },
    { slug: 'fiestas', index: 2, key: 'heroParty' },
    { slug: 'naturaleza-viva', index: 4, key: 'heroNature' }
  ];

  const SURFACES = ['blush', 'violet', 'mint', 'sand', 'sky', 'night'];
  const COLOR_FAMILIES = ['all', 'warm', 'green', 'blue', 'violet', 'neutral'];
  const FAVORITES_KEY = 'cromapacks:favorites:v1';

  const state = {
    query: '',
    category: 'all',
    color: 'all',
    sort: 'featured',
    openSlug: null,
    packPushed: false
  };

  let packs = [];
  let categories = [];
  let favorites = new Set();
  let app = {};
  let toastTimer = null;

  function localText(value) {
    if (!value) return '';
    if (typeof value === 'string') return value;
    return value[LANG] || value.en || value.es || '';
  }

  function packName(pack) { return localText(pack.name); }
  function packDescription(pack) { return localText(pack.description); }
  function designName(design) {
    return LANG === 'es' ? (design.name || design.english) : (design.english || design.name);
  }
  function authorLabel(author) {
    if (!author) return '';
    if (author.github) return '@' + author.github;
    return author.name || '';
  }
  function authorUrl(author) {
    if (!author) return '';
    if (author.url) return author.url;
    if (author.github) return 'https://github.com/' + encodeURIComponent(author.github);
    return '';
  }
  function authorHTML(pack) {
    const author = pack.author || {};
    const label = esc(authorLabel(author));
    const url = authorUrl(author);
    return url ? '<a class="author-link" href="' + esc(url) + '" target="_blank" rel="noopener">' + label + '</a>' : '<span>' + label + '</span>';
  }
  function categoryName(id) {
    const found = categories.find(c => c.id === id);
    return found ? localText(found.name) : id;
  }
  function designsLabel(count) {
    return count === 1 ? t('designsCountOne') : t('designsCount', { n: count });
  }
  function viewDesignsLabel(count) {
    return count === 1 ? t('viewDesignsOne') : t('viewDesigns', { n: count });
  }
  function packImage(pack) {
    return pack.previews && pack.previews.length ? pack.previews[0] : '';
  }
  function packBySlug(slug) { return packs.find(p => p.slug === slug); }
  function galleryUrl() {
    return ROOT + (LANG === 'es' ? 'es/' : '');
  }
  function packPageUrl(slug) {
    return ROOT + (LANG === 'es' ? 'es/' : '') + 'packs/' + encodeURIComponent(slug) + '/';
  }
  function packUrl(slug) { return packPageUrl(slug); }
  function surfaceFor(pack) {
    return SURFACES.includes(pack.surface) ? pack.surface : 'blush';
  }

  /* ---------- Favorites (localStorage, no account) ---------- */

  function loadFavorites() {
    try {
      const raw = JSON.parse(localStorage.getItem(FAVORITES_KEY) || '[]');
      return new Set(Array.isArray(raw) ? raw.filter(item => typeof item === 'string') : []);
    } catch {
      return new Set();
    }
  }

  function saveFavorites() {
    try { localStorage.setItem(FAVORITES_KEY, JSON.stringify(Array.from(favorites))); } catch { /* storage may be unavailable */ }
  }

  function favoriteButtonHTML(slug, withLabel) {
    const saved = favorites.has(slug);
    const label = saved ? t('savedPack') : t('savePack');
    const cls = 'fav-btn' + (withLabel ? ' btn btn-outline btn-fav' : '') + (saved ? ' is-saved' : '');
    return '<button class="' + cls + '" type="button" data-favorite="' + esc(slug) + '" aria-pressed="' + (saved ? 'true' : 'false') +
      '" aria-label="' + esc(label) + '" title="' + esc(label) + '">' + ICONS.heart +
      (withLabel ? '<span class="fav-label">' + esc(label) + '</span>' : '') + '</button>';
  }

  function updateFavoriteButtons(slug) {
    const saved = favorites.has(slug);
    const label = saved ? t('savedPack') : t('savePack');
    $$('[data-favorite]').forEach(button => {
      if (button.dataset.favorite !== slug) return;
      button.classList.toggle('is-saved', saved);
      button.setAttribute('aria-pressed', saved ? 'true' : 'false');
      button.setAttribute('aria-label', label);
      button.setAttribute('title', label);
      const caption = button.querySelector('.fav-label');
      if (caption) caption.textContent = label;
    });
  }

  function toggleFavorite(slug) {
    if (favorites.has(slug)) favorites.delete(slug);
    else favorites.add(slug);
    saveFavorites();
    updateFavoriteButtons(slug);
    return favorites.has(slug);
  }

  /* ---------- Color family filter ---------- */

  function hexToHsl(hex) {
    if (!/^#[0-9a-fA-F]{6}$/.test(hex || '')) return null;
    const r = parseInt(hex.slice(1, 3), 16) / 255, g = parseInt(hex.slice(3, 5), 16) / 255, b = parseInt(hex.slice(5, 7), 16) / 255;
    const max = Math.max(r, g, b), min = Math.min(r, g, b), d = max - min, l = (max + min) / 2;
    if (d === 0) return { h: 0, s: 0, l };
    const s = d / (1 - Math.abs(2 * l - 1));
    let h = max === r ? ((g - b) / d + 6) % 6 : max === g ? (b - r) / d + 2 : (r - g) / d + 4;
    return { h: h * 60, s, l };
  }

  function colorFamily(pack) {
    const hex = pack.designs && pack.designs[0] && pack.designs[0].color;
    const hsl = hexToHsl(hex);
    if (!hsl || hsl.s < 0.18 || hsl.l > 0.92 || hsl.l < 0.08) return 'neutral';
    if (hsl.h < 60 || hsl.h >= 330) return 'warm';
    if (hsl.h < 175) return 'green';
    if (hsl.h < 260) return 'blue';
    return 'violet';
  }

  function toast(message) {
    const el = $('#toast');
    if (!el) return;
    el.textContent = message;
    el.classList.add('is-visible');
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => el.classList.remove('is-visible'), 2800);
  }

  function showError(el, message) {
    if (!el) return;
    el.textContent = message;
    el.hidden = false;
  }
  function clearError(el) {
    if (!el) return;
    el.textContent = '';
    el.hidden = true;
  }

  /* ---------- i18n + URL ---------- */

  function applyI18n() {
    document.documentElement.lang = LANG;
    $$('[data-i18n]').forEach(el => { const key = el.dataset.i18n; if (L[key] != null) el.textContent = L[key]; });
    $$('[data-i18n-html]').forEach(el => { const key = el.dataset.i18nHtml; if (L[key] != null) el.innerHTML = L[key]; });
    $$('[data-i18n-placeholder]').forEach(el => { const key = el.dataset.i18nPlaceholder; if (L[key] != null) el.placeholder = L[key]; });
    $$('[data-i18n-aria]').forEach(el => { const key = el.dataset.i18nAria; if (L[key] != null) el.setAttribute('aria-label', L[key]); });
    $$('[data-i18n-title]').forEach(el => { const key = el.dataset.i18nTitle; if (L[key] != null) el.setAttribute('title', L[key]); });
    const year = $('#year');
    if (year) year.textContent = String(new Date().getFullYear());
    updateLangLinks();
  }

  function updateLangLinks() {
    const search = location.search || '';
    const params = new URLSearchParams(search);
    params.delete('lang');
    const qs = params.toString();
    $$('[data-lang-link]').forEach(link => {
      const target = link.dataset.langLink;
      const prefix = target === 'es' ? 'es/' : '';
      if (IS_PACK_PAGE) {
        link.href = ROOT + prefix + 'packs/' + encodeURIComponent(PAGE_SLUG) + '/';
      } else {
        link.href = ROOT + prefix + (qs ? '?' + qs : '');
      }
      const active = target === LANG;
      link.setAttribute('aria-current', active ? 'true' : 'false');
      link.classList.toggle('is-active', active);
    });
  }

  function updateUrl(patch, push) {
    const params = new URLSearchParams(location.search);
    for (const [key, value] of Object.entries(patch)) {
      const isDefault = (key === 'q' && !value) || (key === 'cat' && (!value || value === 'all')) ||
        (key === 'color' && (!value || value === 'all')) ||
        (key === 'sort' && (!value || value === 'featured')) || (key === 'pack' && !value);
      if (isDefault || value === null || value === undefined) params.delete(key);
      else params.set(key, value);
    }
    const qs = params.toString();
    const next = location.pathname + (qs ? '?' + qs : '') + location.hash;
    if (push) history.pushState({}, '', next);
    else history.replaceState({}, '', next);
    updateLangLinks();
  }

  function readUrl() {
    const params = new URLSearchParams(location.search);
    const q = params.get('q') || '';
    const cat = params.get('cat') || 'all';
    const color = params.get('color') || 'all';
    const sort = params.get('sort') || 'featured';
    state.query = q;
    state.category = (cat === 'saved' || categories.some(c => c.id === cat)) ? cat : 'all';
    state.color = COLOR_FAMILIES.includes(color) ? color : 'all';
    state.sort = ['featured', 'votes', 'newest', 'az'].includes(sort) ? sort : 'featured';
    const searchInput = $('#searchInput');
    if (searchInput) searchInput.value = state.query;
    const sortSelect = $('#sortSelect');
    if (sortSelect) sortSelect.value = state.sort;
    const colorSelect = $('#colorSelect');
    if (colorSelect) colorSelect.value = state.color;
    return params.get('pack');
  }

  /* ---------- data ---------- */

  function hydrate() {
    app = CATALOG.app || {};
    categories = Array.isArray(CATALOG.categories) ? CATALOG.categories : [];
    packs = (CATALOG.packs || []).map(pack => {
      const copy = JSON.parse(JSON.stringify(pack));
      copy.votes = Number(copy.votes) || 0;
      return copy;
    });
    favorites = loadFavorites();
  }

  function searchHaystack(pack) {
    const parts = [
      localText(pack.name), pack.name && pack.name.en, pack.name && pack.name.es,
      localText(pack.description), pack.description && pack.description.en, pack.description && pack.description.es,
      authorLabel(pack.author), pack.author && pack.author.name, categoryName(pack.category),
      ...(pack.tags || []),
      ...(pack.designs || []).flatMap(d => [d.name, d.english, d.collection])
    ];
    return normalize(parts.filter(Boolean).join(' '));
  }

  function visiblePacks() {
    const tokens = normalize(state.query).split(/\s+/).filter(Boolean);
    let list = packs.filter(pack => {
      if (state.category === 'saved') { if (!favorites.has(pack.slug)) return false; }
      else if (state.category !== 'all' && pack.category !== state.category) return false;
      if (state.color !== 'all' && colorFamily(pack) !== state.color) return false;
      if (!tokens.length) return true;
      const haystack = searchHaystack(pack);
      return tokens.every(token => haystack.includes(token));
    });
    const collator = new Intl.Collator(LANG === 'es' ? 'es' : 'en', { sensitivity: 'base', numeric: true });
    const byOrder = (a, b) => (a.order || 999) - (b.order || 999) || String(b.createdAt || '').localeCompare(String(a.createdAt || '')) || a.slug.localeCompare(b.slug);
    list = list.slice().sort((a, b) => {
      switch (state.sort) {
        case 'votes': return (b.votes || 0) - (a.votes || 0) || byOrder(a, b);
        case 'newest': return String(b.updatedAt || b.createdAt || '').localeCompare(String(a.updatedAt || a.createdAt || '')) || byOrder(a, b);
        case 'az': return collator.compare(packName(a), packName(b)) || a.slug.localeCompare(b.slug);
        default: return (Number(b.featured) - Number(a.featured)) || byOrder(a, b);
      }
    });
    return list;
  }

  /* ---------- hero + stats ---------- */

  function renderHero() {
    const container = $('#heroFolders');
    if (!container) return;
    const items = [];
    for (const pick of HERO_PICKS) {
      const pack = packBySlug(pick.slug);
      if (!pack) continue;
      const preview = (pack.designs && pack.designs[pick.index] && pack.designs[pick.index].preview) ||
        (pack.previews && pack.previews[pick.index]);
      if (!preview) continue;
      items.push({ src: preview, label: t(pick.key) });
    }
    if (items.length < 6) {
      for (const pack of packs) {
        for (const design of pack.designs || []) {
          if (items.length >= 6) break;
          if (!design.preview || items.some(i => i.src === design.preview)) continue;
          items.push({ src: design.preview, label: designName(design) });
        }
        if (items.length >= 6) break;
      }
    }
    const stage = $('#heroStage');
    if (stage) stage.setAttribute('aria-label', t('heroAlt'));
    container.innerHTML = items.slice(0, 6).map((item, index) =>
      '<div class="hero-folder" style="--i:' + index + '">' +
        '<img src="' + esc(item.src) + '" alt="" width="256" height="256" decoding="async">' +
        '<span>' + esc(item.label) + '</span>' +
      '</div>'
    ).join('');
  }

  function totalDesigns() {
    return packs.reduce((sum, pack) => sum + (Number(pack.designCount) || 0), 0);
  }

  function renderStats() {
    const container = $('#stats');
    if (!container) return;
    const cells = [
      { value: formatNumber(packs.length), label: t('statsPacks'), tone: 'ink' },
      { value: formatNumber(totalDesigns()), label: t('statsDesigns'), tone: 'violet' },
      { value: formatNumber(new Set(packs.map(pack => pack.category)).size), label: t('statsCategories'), tone: 'coral' },
      { value: '0', label: t('statsTelemetry'), tone: 'slate' }
    ];
    container.innerHTML = cells.map(cell =>
      '<div class="stat stat-' + cell.tone + '"><div class="stat-value">' + esc(cell.value) + '</div><div class="stat-label">' + esc(cell.label) + '</div></div>'
    ).join('');
  }

  /* ---------- gallery ---------- */

  function renderChips() {
    const container = $('#categoryChips');
    if (!container) return;
    container.setAttribute('aria-label', t('categoryLabel'));
    const counts = new Map();
    packs.forEach(pack => counts.set(pack.category, (counts.get(pack.category) || 0) + 1));
    const items = [{ id: 'all', label: t('allCategory'), count: packs.length }];
    items.push({ id: 'saved', label: t('savedChip'), count: favorites.size });
    for (const cat of categories) {
      if (!counts.get(cat.id)) continue;
      items.push({ id: cat.id, label: localText(cat.name), count: counts.get(cat.id) });
    }
    container.innerHTML = items.map(item =>
      '<button class="chip' + (state.category === item.id ? ' is-active' : '') + '" type="button" data-cat="' + esc(item.id) +
      '" aria-pressed="' + (state.category === item.id ? 'true' : 'false') + '">' +
      esc(item.label) + '<span class="chip-count">' + item.count + '</span></button>'
    ).join('');
  }

  function voteControl(pack, variant) {
    if (!pack.voteUrl) return '';
    const count = formatNumber(pack.votes || 0);
    const hint = t('voteHint');
    return '<a class="vote-' + variant + '" href="' + esc(pack.voteUrl) + '" target="_blank" rel="noopener" data-vote="' + esc(pack.slug) +
      '" aria-label="' + esc(hint) + '" title="' + esc(hint) + '">' + ICONS.thumb +
      '<span class="js-votes" data-slug="' + esc(pack.slug) + '">' + count + '</span></a>';
  }

  function voteButtonHTML(pack) {
    if (!pack.voteUrl) return '';
    return '<a class="btn btn-outline btn-vote" href="' + esc(pack.voteUrl) + '" target="_blank" rel="noopener" data-vote="' + esc(pack.slug) +
      '" title="' + esc(t('voteHint')) + '">' + ICONS.thumb + '<span>' + esc(t('voteOnGithub')) + '</span>' +
      '<span class="vote-pill-count js-votes" data-slug="' + esc(pack.slug) + '">' + formatNumber(pack.votes || 0) + '</span></a>';
  }

  function tagList(pack) {
    return '<div class="pack-tags">' + (pack.tags || []).slice(0, 6).map(tag => '<span class="tag">' + esc(tag) + '</span>').join('') + '</div>';
  }

  function packCardHTML(pack, index) {
    const featured = Boolean(pack.featured);
    const previews = (pack.previews || []).slice(0, featured ? 4 : 3);
    const icons = previews.map((src, i) =>
      '<img class="pack-icon pk-' + (i + 1) + '" src="' + esc(src) + '" alt="" width="256" height="256" loading="lazy" decoding="async">'
    ).join('');
    const url = packPageUrl(pack.slug);
    return (
      '<article class="pack-card' + (featured ? ' is-featured' : '') + '" data-slug="' + esc(pack.slug) + '" data-surface="' + surfaceFor(pack) +
        '" style="--i:' + index + '" aria-label="' + esc(packName(pack)) + '">' +
        '<div class="pack-stage">' +
          '<span class="pack-cat">' + esc(categoryName(pack.category)) + '</span>' +
          '<div class="stage-actions">' + favoriteButtonHTML(pack.slug, false) + voteControl(pack, 'chip') + '</div>' +
          '<div class="pack-icons" aria-hidden="true">' + icons + '</div>' +
        '</div>' +
        '<div class="pack-body">' +
          (featured ? '<p class="featured-kicker">' + ICONS.spark + '<span>' + esc(t('featuredKicker')) + '</span></p>' : '') +
          '<div class="pack-head">' +
            '<a class="pack-name" href="' + esc(url) + '">' + esc(packName(pack)) + '</a>' +
            '<span class="pack-author">' + esc(t('by')) + ' ' + authorHTML(pack) + (pack.official ? ' <span class="official-dot" title="' + esc(t('official')) + '"></span>' : '') + '</span>' +
          '</div>' +
          '<p class="pack-desc">' + esc(packDescription(pack)) + '</p>' +
          tagList(pack) +
          '<div class="pack-foot">' +
            '<a class="pack-details" href="' + esc(url) + '">' + esc(viewDesignsLabel(pack.designCount)) + ICONS.arrowRight + '</a>' +
            '<a class="btn btn-coral btn-download" href="' + esc(pack.file) + '" download="' + esc(pack.downloadName) + '" data-download="' + esc(pack.slug) + '" title="' + esc(pack.downloadName) + '">' + ICONS.download + '<span>' + esc(t('download')) + '</span></a>' +
          '</div>' +
        '</div>' +
      '</article>'
    );
  }

  function renderGrid() {
    const grid = $('#packGrid');
    const empty = $('#emptyState');
    const count = $('#resultCount');
    if (!grid) return;
    const list = visiblePacks();
    count.textContent = list.length === 1 ? t('resultCountOne') : t('resultCount', { n: list.length });
    if (!list.length) {
      grid.innerHTML = '';
      const savedOnly = state.category === 'saved' && !state.query && state.color === 'all';
      const title = $('#emptyState h3');
      const text = $('#emptyState p');
      if (title) title.textContent = savedOnly ? t('emptySavedTitle') : t('emptyTitle');
      if (text) text.textContent = savedOnly ? t('emptySavedText') : t('emptyText');
      empty.hidden = false;
      return;
    }
    empty.hidden = true;
    grid.innerHTML = list.map((pack, index) => packCardHTML(pack, index)).join('');
  }

  /* ---------- pack dialog ---------- */

  function designTileHTML(design) {
    let visual;
    if (design.preview) {
      visual = '<img src="' + esc(design.preview) + '" alt="" width="128" height="128" loading="lazy" decoding="async">';
    } else {
      const color = /^#[0-9a-fA-F]{6}$/.test(design.color || '') ? design.color : '#8B5CF6';
      const end = /^#[0-9a-fA-F]{6}$/.test(design.end || '') ? design.end : '#1D1A27';
      visual = '<span class="design-swatch" style="background:linear-gradient(135deg,' + esc(color) + ',' + esc(end) + ')" title="' + esc(t('previewUnavailable')) + '"></span>';
    }
    return '<div class="design-tile">' + visual +
      '<span class="design-name">' + esc(designName(design)) + '</span>' +
      '<span class="design-collection">' + esc(design.collection || 'Studio') + '</span></div>';
  }

  function renderPackDialog(pack) {
    const content = $('#packDialogContent');
    if (!content) return;
    const surface = surfaceFor(pack);
    const previews = (pack.previews || []).slice(0, 4);
    const icons = previews.map((src, i) =>
      '<img class="dialog-icon dk-' + (i + 1) + '" src="' + esc(src) + '" alt="" width="256" height="256" decoding="async">'
    ).join('');
    const partial = pack.previewCount < pack.designCount;
    const voteInner = ICONS.thumb + '<span>' + esc(t('voteOnGithub')) + '</span><span class="vote-pill-count js-votes" data-slug="' + esc(pack.slug) + '">' + formatNumber(pack.votes || 0) + '</span>';
    const voteBlock = pack.voteUrl
      ? '<a class="btn btn-outline btn-vote" href="' + esc(pack.voteUrl) + '" target="_blank" rel="noopener" data-vote="' + esc(pack.slug) + '" title="' + esc(t('voteHint')) + '">' + voteInner + '</a>'
      : '<span class="btn btn-outline btn-vote is-static" title="' + esc(t('voteHint')) + '">' + voteInner + '</span>';
    content.innerHTML =
      '<div class="dialog-hero" data-surface="' + surface + '">' +
        '<button class="modal-close modal-close-onstage" type="button" data-close-dialog aria-label="' + esc(t('close')) + '">' + ICONS.close + '</button>' +
        '<div class="dialog-hero-copy">' +
          '<div class="dialog-chips">' +
            '<span class="pack-cat">' + esc(categoryName(pack.category)) + '</span>' +
            (pack.official ? '<span class="official-chip">' + ICONS.spark + '<span>Nirela · ' + esc(t('official')) + '</span></span>' : '') +
          '</div>' +
          '<h2 id="packDialogTitle">' + esc(packName(pack)) + '</h2>' +
          '<p class="dialog-author">' + esc(t('by')) + ' ' + authorHTML(pack) + '</p>' +
          '<p class="dialog-desc">' + esc(packDescription(pack)) + '</p>' +
          tagList(pack) +
          '<div class="dialog-actions">' +
            '<a class="btn btn-coral" href="' + esc(pack.file) + '" download="' + esc(pack.downloadName) + '" data-download="' + esc(pack.slug) + '">' + ICONS.download + '<span>' + esc(t('downloadPack')) + '</span></a>' +
            voteBlock +
            '<button class="icon-btn icon-btn-stage" type="button" data-share="' + esc(pack.slug) + '" aria-label="' + esc(t('sharePack')) + '" title="' + esc(t('sharePack')) + '">' + ICONS.share + '</button>' +
          '</div>' +
        '</div>' +
        '<div class="dialog-icons" aria-hidden="true">' + icons + '</div>' +
      '</div>' +
      '<div class="dialog-body">' +
        '<div class="dialog-section-head">' +
          '<h3>' + esc(t('insidePack')) + '</h3>' +
          '<span class="count-pill">' + esc(designsLabel(pack.designCount)) + '</span>' +
        '</div>' +
        (partial ? '<p class="dialog-note">' + esc(t('showingPartial', { shown: pack.previewCount, total: pack.designCount })) + '</p>' : '') +
        '<div class="design-grid">' + (pack.designs || []).map(designTileHTML).join('') + '</div>' +
        '<div class="install-block">' +
          '<h3>' + esc(t('installTitle')) + '</h3>' +
          '<ol class="install-steps">' +
            '<li><span class="step-num">01</span><div><h4>' + esc(t('install1Title')) + '</h4><p>' + esc(t('install1Text')) + '</p></div></li>' +
            '<li><span class="step-num">02</span><div><h4>' + esc(t('install2Title')) + '</h4><p>' + esc(t('install2Text')) + '</p></div></li>' +
            '<li><span class="step-num">03</span><div><h4>' + esc(t('install3Title')) + '</h4><p>' + esc(t('install3Text')) + '</p></div></li>' +
          '</ol>' +
          '<div class="install-foot">' +
            '<a class="btn btn-outline btn-sm" href="' + esc(app.storeUrl || 'https://apps.microsoft.com/detail/9P7XBX272WJV') + '" target="_blank" rel="noopener">' + esc(t('getCromaleta')) + ICONS.arrowUpRight + '</a>' +
            '<span class="fine">Cromaleta ' + esc(app.version || '1.0.0') + ' · MIT</span>' +
          '</div>' +
        '</div>' +
      '</div>';
  }

  function openPackDialog(slug, options) {
    const opts = options || {};
    const pack = packBySlug(slug);
    if (!pack) return;
    state.openSlug = slug;
    state.packPushed = Boolean(opts.push);
    renderPackDialog(pack);
    const dialog = $('#packDialog');
    if (!dialog) return;
    if (!dialog.open) dialog.showModal();
    document.body.classList.add('modal-open');
    if (opts.scrollTop !== false) $('#packDialogContent').scrollTop = 0;
    if (opts.push) updateUrl({ pack: slug }, true);
  }

  function closeDialogElement(dialog) {
    if (dialog && dialog.open) dialog.close();
  }

  async function copyText(text) {
    try {
      if (navigator.clipboard && window.isSecureContext) {
        await navigator.clipboard.writeText(text);
        return true;
      }
    } catch { /* fall through */ }
    try {
      const area = document.createElement('textarea');
      area.value = text;
      area.setAttribute('readonly', '');
      area.style.position = 'fixed';
      area.style.opacity = '0';
      document.body.appendChild(area);
      area.select();
      const ok = document.execCommand('copy');
      area.remove();
      return ok;
    } catch {
      return false;
    }
  }

  /* ---------- live votes ---------- */

  function applyVote(slug, count) {
    const pack = packBySlug(slug);
    if (!pack) return;
    pack.votes = count;
    $$('.js-votes').forEach(el => {
      if (el.dataset.slug === slug) el.textContent = formatNumber(count);
    });
    renderStats();
    if (state.sort === 'votes') renderGrid();
  }

  async function refreshVotes() {
    const targets = packs.filter(pack => Number.isInteger(pack.issueNumber) && pack.issueNumber > 0);
    if (!targets.length) return;
    const now = Date.now();
    const cacheTtl = 5 * 60 * 1000;
    await Promise.allSettled(targets.map(async pack => {
      const key = 'cromavote:' + pack.slug + ':' + pack.issueNumber;
      try {
        const cached = sessionStorage.getItem(key);
        if (cached) {
          const parsed = JSON.parse(cached);
          if (parsed && now - parsed.t < cacheTtl && typeof parsed.v === 'number') {
            if (parsed.v !== pack.votes) applyVote(pack.slug, parsed.v);
            return;
          }
        }
      } catch { /* ignore storage errors */ }
      const controller = new AbortController();
      const timer = setTimeout(() => controller.abort(), 5000);
      try {
        let count = 0;
        for (let page = 1; page <= 3; page++) {
          const response = await fetch('https://api.github.com/repos/' + REPO + '/issues/' + pack.issueNumber +
            '/reactions?per_page=100&page=' + page, {
            headers: { Accept: 'application/vnd.github+json' },
            signal: controller.signal
          });
          if (!response.ok) throw new Error('HTTP ' + response.status);
          const items = await response.json();
          if (!Array.isArray(items)) throw new Error('Unexpected payload');
          count += items.filter(item => item && item.content === '+1').length;
          if (items.length < 100) break;
        }
        try { sessionStorage.setItem(key, JSON.stringify({ v: count, t: Date.now() })); } catch { /* ignore */ }
        if (count !== pack.votes) applyVote(pack.slug, count);
      } catch {
        /* Keep the catalog count when the GitHub API is unavailable or rate-limited. */
      } finally {
        clearTimeout(timer);
      }
    }));
  }

  /* ---------- submit dialog ---------- */

  const submit = {
    file: null,
    info: null,
    meta: null,
    proposal: null,
    step: 1
  };

  function setSubmitStep(step, focus) {
    submit.step = step;
    $$('.submit-step').forEach(section => { section.hidden = Number(section.dataset.step) !== step; });
    $$('#submitStepper li').forEach(item => {
      const value = Number(item.dataset.stepIndicator);
      item.classList.toggle('is-active', value === step);
      item.classList.toggle('is-done', value < step);
      if (value === step) item.setAttribute('aria-current', 'step');
      else item.removeAttribute('aria-current');
    });
    const scroll = $('#submitDialog .modal-scroll');
    if (scroll) scroll.scrollTop = 0;
    if (focus) {
      const drop = $('#dropzone');
      const target = step === 1
        ? (drop && !drop.hidden ? drop : $('#changeFile'))
        : step === 2 ? $('#packNameInput') : $('.submit-step[data-step="3"]');
      if (target) target.focus({ preventScroll: true });
    }
  }

  function resetSubmit() {
    submit.file = null;
    submit.info = null;
    submit.meta = null;
    submit.proposal = null;
    const input = $('#packFileInput');
    if (input) input.value = '';
    const drop = $('#dropzone');
    const summary = $('#fileSummary');
    if (drop) drop.hidden = false;
    if (summary) { summary.hidden = true; summary.innerHTML = ''; }
    clearError($('#fileError'));
    clearError($('#metaError'));
    clearError($('#publishError'));
    const next = $('#toStep2');
    if (next) next.disabled = true;
    const form = $('#submitForm');
    if (form) form.reset();
    const counter = $('#descCount');
    if (counter) counter.textContent = '0 / 400';
    const proposalHint = $('#proposalHint');
    if (proposalHint) proposalHint.hidden = true;
    setSubmitStep(1, false);
  }

  function openSubmitDialog() {
    const dialog = $('#submitDialog');
    if (!dialog) return;
    resetSubmit();
    if (!dialog.open) dialog.showModal();
    document.body.classList.add('modal-open');
    const drop = $('#dropzone');
    if (drop) drop.focus({ preventScroll: true });
  }

  function renderFileSummary() {
    const summary = $('#fileSummary');
    const drop = $('#dropzone');
    const info = submit.info;
    if (!summary || !info) return;
    const swatches = info.designs.slice(0, 12).map(design =>
      '<div class="mini-design" title="' + esc(LANG === 'es' ? design.name : design.english) + '">' +
        '<span style="background:linear-gradient(135deg,' + esc(design.color) + ',' + esc(design.end) + ')"></span>' +
        '<small>' + esc(LANG === 'es' ? design.name : design.english) + '</small>' +
      '</div>'
    ).join('');
    const extra = info.designs.length > 12 ? '<div class="mini-more">+' + (info.designs.length - 12) + '</div>' : '';
    summary.innerHTML =
      '<div class="summary-card">' +
        '<div class="summary-head">' +
          '<span class="summary-file-icon">' + ICONS.box + '</span>' +
          '<div class="summary-file-meta">' +
            '<strong>' + esc(submit.file.name) + '</strong>' +
            '<span>' + esc(CromaPack.formatBytes(submit.file.size)) + ' · ' + esc(t('fileDesigns', { n: info.designs.length })) + '</span>' +
          '</div>' +
          '<span class="ok-badge">' + ICONS.check + '<span>' + esc(t('fileReady')) + '</span></span>' +
        '</div>' +
        '<div class="swatch-grid">' + swatches + extra + '</div>' +
        '<button class="btn btn-ghost btn-sm change-file" type="button" id="changeFile">' + esc(t('changeFile')) + '</button>' +
      '</div>';
    summary.hidden = false;
    drop.hidden = true;
    $('#toStep2').disabled = false;
    $('#changeFile').addEventListener('click', () => {
      submit.file = null;
      submit.info = null;
      const input = $('#packFileInput');
      if (input) input.value = '';
      summary.hidden = true;
      drop.hidden = false;
      $('#toStep2').disabled = true;
      clearError($('#fileError'));
      drop.focus();
    });
  }

  async function handlePackFile(file) {
    clearError($('#fileError'));
    if (!file) return;
    if (!/\.cromapack$/i.test(file.name || '')) {
      showError($('#fileError'), t('fileTypeError'));
      return;
    }
    if (file.size > CromaPack.MAX_PACK_BYTES) {
      showError($('#fileError'), t('fileTooBig'));
      return;
    }
    let text;
    try {
      text = await file.text();
    } catch {
      showError($('#fileError'), t('fileReadError'));
      return;
    }
    const result = CromaPack.parsePackText(text);
    if (!result.ok) {
      showError($('#fileError'), result.error);
      return;
    }
    submit.file = file;
    submit.info = result;
    renderFileSummary();
  }

  function renderPublishSummary() {
    const info = submit.info;
    const meta = submit.meta;
    if (!info || !meta) return;
    $('#publishSummary').innerHTML =
      '<div class="publish-pack">' +
        '<div class="publish-pack-icons">' + info.designs.slice(0, 4).map(design =>
          '<span style="background:linear-gradient(135deg,' + esc(design.color) + ',' + esc(design.end) + ')"></span>'
        ).join('') + '</div>' +
        '<div class="publish-pack-text">' +
          '<strong>' + esc(meta.name) + '</strong>' +
          '<span>' + esc(t('by')) + ' ' + esc(meta.author) + ' · ' + esc(categoryName(meta.category)) + '</span>' +
        '</div>' +
        '<span class="count-pill">' + esc(designsLabel(info.designs.length)) + '</span>' +
      '</div>' +
      '<dl class="publish-facts">' +
        '<div><dt>' + esc(t('packSummaryFile')) + '</dt><dd>' + esc(submit.file.name) + '</dd></div>' +
        '<div><dt>' + esc(t('packSummarySize')) + '</dt><dd>' + esc(CromaPack.formatBytes(submit.file.size)) + '</dd></div>' +
        '<div><dt>' + esc(t('packSummaryDesigns')) + '</dt><dd>' + esc(String(info.designs.length)) + '</dd></div>' +
      '</dl>' +
      '<p class="publish-desc">' + esc(meta.description) + '</p>' +
      (meta.tags.length ? '<div class="pack-tags">' + meta.tags.map(tag => '<span class="tag">' + esc(tag) + '</span>').join('') + '</div>' : '');
    $('#openGithubIssue').href = submit.proposal.url;
  }

  function bindSubmitEvents() {
    const dialog = $('#submitDialog');
    if (!dialog) return;
    $$('[data-open-submit]').forEach(button => button.addEventListener('click', openSubmitDialog));
    const drop = $('#dropzone');
    const input = $('#packFileInput');
    drop.addEventListener('click', () => input.click());
    drop.addEventListener('keydown', event => {
      if (event.key === 'Enter' || event.key === ' ') { event.preventDefault(); input.click(); }
    });
    input.addEventListener('change', () => handlePackFile(input.files && input.files[0]));
    ['dragenter', 'dragover'].forEach(type => drop.addEventListener(type, event => {
      event.preventDefault();
      drop.classList.add('is-dragover');
    }));
    ['dragleave', 'dragend', 'drop'].forEach(type => drop.addEventListener(type, event => {
      event.preventDefault();
      drop.classList.remove('is-dragover');
    }));
    drop.addEventListener('drop', event => {
      const file = event.dataTransfer && event.dataTransfer.files && event.dataTransfer.files[0];
      if (file) handlePackFile(file);
    });
    $('#toStep2').addEventListener('click', () => {
      if (!submit.info) return;
      setSubmitStep(2, true);
    });
    $('#backTo1').addEventListener('click', () => setSubmitStep(1, true));
    $('#backTo2').addEventListener('click', () => setSubmitStep(2, true));
    const desc = $('#packDescInput');
    const counter = $('#descCount');
    desc.addEventListener('input', () => { counter.textContent = Math.min(desc.value.length, 999) + ' / 400'; });
    $('#submitForm').addEventListener('submit', event => {
      event.preventDefault();
      const errorEl = $('#metaError');
      clearError(errorEl);
      const name = $('#packNameInput').value.trim();
      const description = $('#packDescInput').value.replace(/\s+/g, ' ').trim();
      const author = $('#packAuthorInput').value.trim();
      const category = $('#packCategorySelect').value;
      const rawTags = $('#packTagsInput').value.split(/[,\n;]+/).map(tag => tag.trim().replace(/^#/, '')).filter(Boolean);
      if (!name || !description || !author) { showError(errorEl, t('metaRequired')); return; }
      if (name.length > 80) { showError(errorEl, t('metaNameLong')); return; }
      if (description.length > 400) { showError(errorEl, t('metaDescLong')); return; }
      if (author.length > 60) { showError(errorEl, t('metaAuthorLong')); return; }
      if (rawTags.length > 5) { showError(errorEl, t('metaTagsLimit')); return; }
      if (rawTags.some(tag => tag.length > 24)) { showError(errorEl, t('metaTagLong')); return; }
      const tags = CromaPack.normalizeTags(rawTags);
      submit.meta = { name, description, author, category, tags };
      submit.proposal = CromaPack.buildIssue(submit.meta);
      renderPublishSummary();
      setSubmitStep(3, true);
    });
    $('#copyProposal').addEventListener('click', async () => {
      if (!submit.proposal) return;
      const ok = await copyText(submit.proposal.title + '\n\n' + submit.proposal.body);
      toast(ok ? t('proposalCopied') : t('copyFailed'));
    });
    const openLink = $('#openGithubIssue');
    openLink.addEventListener('click', () => {
      const hint = $('#proposalHint');
      if (hint) hint.hidden = false;
    });
  }

  /* ---------- events ---------- */

  function bindEvents() {
    const searchInput = $('#searchInput');
    const searchClear = $('#searchClear');
    const sortSelect = $('#sortSelect');
    const colorSelect = $('#colorSelect');

    function syncSearchClear() {
      if (searchClear) searchClear.hidden = !searchInput.value;
    }
    function onSearch() {
      state.query = searchInput.value;
      syncSearchClear();
      renderGrid();
      updateUrl({ q: state.query });
    }
    searchInput.addEventListener('input', onSearch);
    searchClear.addEventListener('click', () => {
      searchInput.value = '';
      state.query = '';
      syncSearchClear();
      renderGrid();
      updateUrl({ q: '' });
      searchInput.focus();
    });
    sortSelect.addEventListener('change', () => {
      state.sort = sortSelect.value;
      renderGrid();
      updateUrl({ sort: state.sort });
    });
    if (colorSelect) colorSelect.addEventListener('change', () => {
      state.color = colorSelect.value;
      renderGrid();
      updateUrl({ color: state.color });
    });
    $('#categoryChips').addEventListener('click', event => {
      const chip = event.target.closest('[data-cat]');
      if (!chip) return;
      state.category = chip.dataset.cat;
      renderChips();
      renderGrid();
      updateUrl({ cat: state.category });
    });
    $('#emptyClear').addEventListener('click', () => {
      searchInput.value = '';
      state.query = '';
      state.category = 'all';
      state.color = 'all';
      state.sort = 'featured';
      sortSelect.value = 'featured';
      if (colorSelect) colorSelect.value = 'all';
      syncSearchClear();
      renderChips();
      renderGrid();
      updateUrl({ q: '', cat: null, color: null, sort: null });
    });

    const grid = $('#packGrid');
    grid.addEventListener('click', event => {
      const vote = event.target.closest('[data-vote]');
      if (vote) return;
      const download = event.target.closest('[data-download]');
      if (download) {
        toast(t('downloading', { name: download.getAttribute('download') || '' }));
        return;
      }
      const fav = event.target.closest('[data-favorite]');
      if (fav) {
        event.preventDefault();
        const slug = fav.dataset.favorite;
        const saved = toggleFavorite(slug);
        renderChips();
        if (state.category === 'saved') renderGrid();
        toast(saved ? t('savedToast') : t('unsavedToast'));
        return;
      }
      if (event.target.closest('a')) return;
      const card = event.target.closest('.pack-card');
      if (card) location.href = packPageUrl(card.dataset.slug);
    });

    const packDialog = $('#packDialog');
    const submitDialog = $('#submitDialog');
    [packDialog, submitDialog].forEach(dialog => {
      if (!dialog) return;
      dialog.addEventListener('click', event => {
        if (event.target === dialog) dialog.close();
        if (event.target.closest('[data-close-dialog]')) dialog.close();
      });
      dialog.addEventListener('close', () => {
        if (!$$('dialog[open]').length) document.body.classList.remove('modal-open');
      });
    });
    if (packDialog) {
      packDialog.addEventListener('close', () => {
        if (state.openSlug) {
          const fromPush = state.packPushed;
          state.openSlug = null;
          state.packPushed = false;
          const params = new URLSearchParams(location.search);
          if (fromPush && params.get('pack')) history.back();
          else updateUrl({ pack: null });
        }
      });
      packDialog.addEventListener('click', async event => {
        const share = event.target.closest('[data-share]');
        if (share) {
          const ok = await copyText(packPageUrl(share.dataset.share));
          toast(ok ? t('copied') : t('copyFailed'));
          return;
        }
        const download = event.target.closest('[data-download]');
        if (download) toast(t('downloading', { name: download.getAttribute('download') || '' }));
      });
    }

    document.addEventListener('keydown', event => {
      if (event.key === '/' && !event.ctrlKey && !event.metaKey && !event.altKey) {
        const tag = (event.target.tagName || '').toLowerCase();
        const typing = tag === 'input' || tag === 'textarea' || tag === 'select' || event.target.isContentEditable;
        if (typing || $$('dialog[open]').length) return;
        event.preventDefault();
        searchInput.focus();
        searchInput.select();
      }
    });

    window.addEventListener('popstate', () => {
      const packSlug = readUrl();
      renderChips();
      renderGrid();
      if (packSlug && packBySlug(packSlug)) openPackDialog(packSlug, { push: false });
      else if (state.openSlug) closeDialogElement(packDialog);
    });

    const toolbar = $('#toolbar');
    const updateSticky = () => {
      if (!toolbar) return;
      const offset = window.innerWidth <= 700 ? 68 : 78;
      toolbar.classList.toggle('is-stuck', toolbar.getBoundingClientRect().top <= offset + 0.5);
    };
    window.addEventListener('scroll', updateSticky, { passive: true });
    window.addEventListener('resize', updateSticky);
    updateSticky();
  }

  /* ---------- dedicated pack page ---------- */

  function relatedCardHTML(pack) {
    const icons = (pack.previews || []).slice(0, 3).map((src, i) =>
      '<img src="' + esc(src) + '" alt="" width="256" height="256" loading="lazy" decoding="async">'
    ).join('');
    return '<a class="related-card" href="' + esc(packPageUrl(pack.slug)) + '" data-surface="' + surfaceFor(pack) + '">' +
      '<span class="related-stage" aria-hidden="true">' + icons + '</span>' +
      '<span class="related-body"><span class="related-cat">' + esc(categoryName(pack.category)) + '</span>' +
      '<strong>' + esc(packName(pack)) + '</strong>' +
      '<span class="related-meta">' + esc(designsLabel(pack.designCount)) + '</span></span></a>';
  }

  function packPageHTML(pack) {
    const surface = surfaceFor(pack);
    const previews = (pack.previews || []).slice(0, 4);
    const heroIcons = previews.map((src, i) =>
      '<img class="dialog-icon dk-' + (i + 1) + '" src="' + esc(src) + '" alt="" width="256" height="256" decoding="async">'
    ).join('');
    const related = packs.filter(other => other.slug !== pack.slug)
      .slice()
      .sort((a, b) => ((b.category === pack.category) - (a.category === pack.category)) ||
        (Number(b.featured) - Number(a.featured)) || ((a.order || 999) - (b.order || 999)))
      .slice(0, 3);
    const explorerDesigns = (pack.designs || []).filter(design => design.preview).slice(0, 12);
    const explorerItems = explorerDesigns.map(design =>
      '<div class="explorer-item"><img src="' + esc(design.preview) + '" alt="" width="256" height="256" loading="lazy" decoding="async"><span>' +
      esc(designName(design)) + '</span></div>'
    ).join('');
    const partial = pack.previewCount < pack.designCount;
    const voteButton = voteButtonHTML(pack);
    const votesFact = (pack.voteUrl || (pack.votes || 0) > 0)
      ? '<div><dt>' + esc(t('packVotes')) + '</dt><dd><span class="js-votes" data-slug="' + esc(pack.slug) + '">' + formatNumber(pack.votes || 0) + '</span></dd></div>'
      : '';
    return (
      '<a class="back-link" href="' + esc(galleryUrl()) + '#gallery">' + ICONS.arrowLeft + '<span>' + esc(t('backToGallery')) + '</span></a>' +
      '<section class="dialog-hero pack-hero" data-surface="' + surface + '" aria-labelledby="packTitle">' +
        '<div class="dialog-hero-copy">' +
          '<div class="dialog-chips">' +
            '<span class="pack-cat">' + esc(categoryName(pack.category)) + '</span>' +
            (pack.official ? '<span class="official-chip">' + ICONS.spark + '<span>Nirela · ' + esc(t('official')) + '</span></span>' : '') +
          '</div>' +
          '<h1 id="packTitle">' + esc(packName(pack)) + '</h1>' +
          '<p class="dialog-author">' + esc(t('by')) + ' ' + authorHTML(pack) + '</p>' +
          '<p class="dialog-desc">' + esc(packDescription(pack)) + '</p>' +
          tagList(pack) +
          '<div class="dialog-actions">' +
            '<a class="btn btn-coral" href="' + esc(pack.file) + '" download="' + esc(pack.downloadName) + '" data-download="' + esc(pack.slug) + '">' + ICONS.download + '<span>' + esc(t('downloadPack')) + '</span></a>' +
            favoriteButtonHTML(pack.slug, true) +
            voteButton +
            '<button class="icon-btn icon-btn-stage" type="button" data-share="' + esc(pack.slug) + '" aria-label="' + esc(t('sharePack')) + '" title="' + esc(t('sharePack')) + '">' + ICONS.share + '</button>' +
          '</div>' +
        '</div>' +
        '<div class="dialog-icons" aria-hidden="true">' + heroIcons + '</div>' +
      '</section>' +
      '<div class="pack-page-grid">' +
        '<div class="pack-page-main">' +
          '<section class="pack-panel" aria-labelledby="insideTitle">' +
            '<div class="dialog-section-head"><h2 id="insideTitle">' + esc(t('insidePack')) + '</h2><span class="count-pill">' + esc(designsLabel(pack.designCount)) + '</span></div>' +
            (partial ? '<p class="dialog-note">' + esc(t('showingPartial', { shown: pack.previewCount, total: pack.designCount })) + '</p>' : '') +
            '<div class="design-grid">' + (pack.designs || []).map(designTileHTML).join('') + '</div>' +
          '</section>' +
          (explorerItems ? '<section class="pack-panel explorer-panel" aria-labelledby="explorerTitle">' +
            '<div class="dialog-section-head explorer-head">' +
              '<div><h2 id="explorerTitle">' + esc(t('explorerTitle')) + '</h2><p class="panel-sub">' + esc(t('explorerSub')) + '</p></div>' +
              '<div class="explorer-controls">' +
                '<div class="seg-control" role="group" aria-label="' + esc(t('explorerThemeLabel')) + '">' +
                  '<button type="button" class="is-active" data-explorer-theme="dark" aria-pressed="true">' + esc(t('explorerDark')) + '</button>' +
                  '<button type="button" data-explorer-theme="light" aria-pressed="false">' + esc(t('explorerLight')) + '</button>' +
                '</div>' +
                '<div class="seg-control" role="group" aria-label="' + esc(t('explorerSizeLabel')) + '">' +
                  '<button type="button" class="is-active" data-explorer-size="medium" aria-pressed="true">' + esc(t('explorerMedium')) + '</button>' +
                  '<button type="button" data-explorer-size="large" aria-pressed="false">' + esc(t('explorerLarge')) + '</button>' +
                '</div>' +
              '</div>' +
            '</div>' +
            '<div class="explorer-mock" id="explorerMock" data-theme="dark" data-size="medium">' +
              '<div class="explorer-bar"><span class="explorer-dots" aria-hidden="true"><i></i><i></i><i></i></span>' +
                '<span class="explorer-path">' + ICONS.folder + '<span>' + esc(t('explorerDesktop')) + '</span></span>' +
                '<span class="explorer-chip">Windows 11</span></div>' +
              '<div class="explorer-content">' + explorerItems + '</div>' +
            '</div>' +
          '</section>' : '') +
          '<section class="pack-panel install-panel" aria-labelledby="installTitle">' +
            '<div class="dialog-section-head"><h2 id="installTitle">' + esc(t('installTitle')) + '</h2></div>' +
            '<ol class="install-steps">' +
              '<li><span class="step-num">01</span><div><h4>' + esc(t('install1Title')) + '</h4><p>' + esc(t('install1Text')) + '</p></div></li>' +
              '<li><span class="step-num">02</span><div><h4>' + esc(t('install2Title')) + '</h4><p>' + esc(t('install2Text')) + '</p></div></li>' +
              '<li><span class="step-num">03</span><div><h4>' + esc(t('install3Title')) + '</h4><p>' + esc(t('install3Text')) + '</p></div></li>' +
            '</ol>' +
            '<div class="install-foot">' +
              '<a class="btn btn-outline btn-sm" href="' + esc(app.storeUrl || 'https://apps.microsoft.com/detail/9P7XBX272WJV') + '" target="_blank" rel="noopener">' + esc(t('getCromaleta')) + ICONS.arrowUpRight + '</a>' +
              '<span class="fine">Cromaleta ' + esc(app.version || '1.0.0') + ' · MIT</span>' +
            '</div>' +
          '</section>' +
        '</div>' +
        '<aside class="pack-page-aside">' +
          '<div class="aside-card">' +
            '<h2>' + esc(t('packDetailsTitle')) + '</h2>' +
            '<dl class="aside-facts">' +
              '<div><dt>' + esc(t('packCategory')) + '</dt><dd>' + esc(categoryName(pack.category)) + '</dd></div>' +
              '<div><dt>' + esc(t('packAuthor')) + '</dt><dd>' + authorHTML(pack) + '</dd></div>' +
              '<div><dt>' + esc(t('packDesigns')) + '</dt><dd>' + formatNumber(pack.designCount || 0) + '</dd></div>' +
              '<div><dt>' + esc(t('packUpdated')) + '</dt><dd>' + esc(pack.updatedAt || pack.createdAt || '') + '</dd></div>' +
              '<div><dt>' + esc(t('packLicense')) + '</dt><dd>' + esc(pack.license || 'MIT') + '</dd></div>' +
              votesFact +
            '</dl>' +
          '</div>' +
          '<div class="aside-card aside-cta">' +
            '<span class="aside-icon">' + ICONS.spark + '</span>' +
            '<h2>' + esc(t('aboutAppTitle')) + '</h2>' +
            '<p>' + esc(t('aboutAppText')) + '</p>' +
            '<a class="btn btn-coral btn-sm" href="' + esc(app.storeUrl || 'https://apps.microsoft.com/detail/9P7XBX272WJV') + '" target="_blank" rel="noopener">' + esc(t('getCromaleta')) + ICONS.arrowUpRight + '</a>' +
            '<a class="text-link" href="' + esc(galleryUrl()) + '#how">' + esc(t('howPacksWork')) + '</a>' +
          '</div>' +
        '</aside>' +
      '</div>' +
      (related.length ? '<section class="related-section" aria-labelledby="relatedTitle">' +
        '<div class="section-heading related-heading"><div><p class="eyebrow"><span class="dot dot-violet"></span><span>' + esc(t('relatedEyebrow')) + '</span></p>' +
        '<h2 id="relatedTitle">' + esc(t('relatedTitle')) + '</h2></div></div>' +
        '<div class="related-grid">' + related.map(relatedCardHTML).join('') + '</div></section>' : '')
    );
  }

  function bindPackPageEvents() {
    const page = $('#packPage');
    if (!page) return;
    page.addEventListener('click', async event => {
      const theme = event.target.closest('[data-explorer-theme]');
      if (theme) {
        const mock = $('#explorerMock');
        if (!mock) return;
        mock.dataset.theme = theme.dataset.explorerTheme;
        $$('[data-explorer-theme]', page).forEach(btn => {
          const active = btn === theme;
          btn.classList.toggle('is-active', active);
          btn.setAttribute('aria-pressed', active ? 'true' : 'false');
        });
        return;
      }
      const size = event.target.closest('[data-explorer-size]');
      if (size) {
        const mock = $('#explorerMock');
        if (!mock) return;
        mock.dataset.size = size.dataset.explorerSize;
        $$('[data-explorer-size]', page).forEach(btn => {
          const active = btn === size;
          btn.classList.toggle('is-active', active);
          btn.setAttribute('aria-pressed', active ? 'true' : 'false');
        });
        return;
      }
      const fav = event.target.closest('[data-favorite]');
      if (fav) {
        event.preventDefault();
        const slug = fav.dataset.favorite;
        const saved = toggleFavorite(slug);
        toast(saved ? t('savedToast') : t('unsavedToast'));
        return;
      }
      const share = event.target.closest('[data-share]');
      if (share) {
        const ok = await copyText(packPageUrl(share.dataset.share));
        toast(ok ? t('copied') : t('copyFailed'));
        return;
      }
      const download = event.target.closest('[data-download]');
      if (download) toast(t('downloading', { name: download.getAttribute('download') || '' }));
    });
  }

  function initPackPage() {
    applyI18n();
    const page = $('#packPage');
    if (!page) return;
    if (!CATALOG || !Array.isArray(CATALOG.packs)) {
      page.innerHTML = '<div class="load-error"><span class="eyebrow"><span class="dot"></span>' + esc(t('loadErrorTitle')) + '</span><p>' + esc(t('catalogMissing')) + '</p></div>';
      return;
    }
    hydrate();
    const pack = packBySlug(PAGE_SLUG);
    if (!pack) {
      document.title = t('notFoundTitle') + ' · Cromaleta Packs';
      page.innerHTML = '<section class="empty-state pack-not-found"><h1>' + esc(t('notFoundTitle')) + '</h1><p>' + esc(t('notFoundText')) + '</p>' +
        '<a class="btn btn-coral" href="' + esc(galleryUrl()) + '">' + esc(t('notFoundCta')) + ICONS.arrowRight + '</a></section>';
      return;
    }
    document.title = packName(pack) + ' · Cromaleta Packs';
    page.innerHTML = packPageHTML(pack);
    bindPackPageEvents();
    refreshVotes();
  }

  /* ---------- boot ---------- */

  function showCatalogError() {
    const grid = $('#packGrid');
    const stats = $('#stats');
    const chips = $('#categoryChips');
    if (stats) stats.innerHTML = '';
    if (chips) chips.innerHTML = '';
    if (grid) {
      grid.innerHTML = '<div class="load-error"><span class="eyebrow"><span class="dot"></span>' + esc(t('loadErrorTitle')) + '</span><p>' + esc(t('catalogMissing')) + '</p></div>';
    }
  }

  function init() {
    if (IS_PACK_PAGE) {
      initPackPage();
      return;
    }
    applyI18n();
    if (!CATALOG || !Array.isArray(CATALOG.packs)) {
      showCatalogError();
      return;
    }
    hydrate();
    const requested = new URLSearchParams(location.search).get('pack');
    if (requested && packBySlug(requested)) {
      // Legacy ?pack= links now land on the dedicated, shareable pack page.
      location.replace(packPageUrl(requested));
      return;
    }
    readUrl();
    renderHero();
    renderStats();
    renderChips();
    renderGrid();
    bindEvents();
    bindSubmitEvents();
    refreshVotes();
  }

  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init);
  else init();
})();
