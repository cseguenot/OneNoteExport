<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0"
								xmlns:xsl="http://www.w3.org/1999/XSL/Transform"
								xmlns:msxsl="urn:schemas-microsoft-com:xslt"
								exclude-result-prefixes="msxsl"
								xmlns:one="http://schemas.microsoft.com/office/onenote/2013/onenote"
>
  <!-- ********************* output = html ********************* -->
  <xsl:output method="html" indent="yes" encoding="utf-8" omit-xml-declaration="yes" />
  <xsl:strip-space elements="*"/>
  <xsl:variable name="defaultDivPadd"	select="2" />

  <!-- ********************* read the list of page's defined quick syles ********************* -->
  <xsl:variable name="quickStyleList">
    <xsl:for-each select="/one:Page/one:QuickStyleDef">
      <xsl:element name="quickStyle">
        <xsl:attribute name="name">
          <xsl:value-of select="./@name" />
        </xsl:attribute>

        <xsl:attribute name="index">
          <xsl:value-of select="./@index"/>
        </xsl:attribute>

        <xsl:attribute name="fontColor">
          <xsl:value-of	select="./@fontColor"/>
        </xsl:attribute>

        <xsl:attribute name="font">
          <xsl:value-of select="./@font"/>
        </xsl:attribute>

        <xsl:attribute name="fontSize">
          <xsl:value-of select="number(./@fontSize)"/>
        </xsl:attribute>

        <xsl:attribute name="spaceBefore">
          <xsl:value-of select="number(./@spaceBefore)"/>
        </xsl:attribute>

        <xsl:attribute name="spaceAfter">
          <xsl:value-of select="./@spaceAfter"/>
        </xsl:attribute>

        <xsl:attribute name="style">
          <xsl:variable name="after">
            <xsl:choose>
              <xsl:when test="@spaceAfter>0.0">
                <xsl:value-of select="concat('padding-bottom:', @spaceAfter, 'px;')"/>
              </xsl:when>
            </xsl:choose>
          </xsl:variable>

          <xsl:variable name="before">
            <xsl:choose>
              <xsl:when test="@spaceBefore>0.0">
                <xsl:value-of select="concat('padding-top:', @spaceBefore, 'px;')"/>
              </xsl:when>
            </xsl:choose>
          </xsl:variable>

          <xsl:value-of select="concat('font:', @font, '; font-size:', @fontSize, 'pt; color:', @fontColor , $before, $after)"/>
        </xsl:attribute>
      </xsl:element>
    </xsl:for-each>
  </xsl:variable>

  <!-- ********************* special case: is page's layout right to left layout? ********************* -->
  <xsl:variable name="isRightToLeft_Page">
    <xsl:value-of disable-output-escaping="yes" select="/one:Page/one:PageSettings/@RTL"/>
  </xsl:variable>

<!--
	************************************************
	one:Page (root)
	************************************************
-->
  <xsl:template match="one:Page">
    <xsl:variable name="pageName"					select="./@name" />
    <xsl:variable name="pageDate"					select="./@dateTime" />
    <xsl:variable name="pageModifiedDate"	select="./@lastModifiedTime" />
    <xsl:variable name="pageLanguage"			select="./@lang" />

    <xsl:text disable-output-escaping='yes'>&lt;!DOCTYPE html&gt;</xsl:text>
    <html lang="en" xmlns="http://www.w3.org/1999/xhtml">
      <head>
        <style>
          p    { font-family:Calibri, Verdana, "sans-serif"; font-size: 11pt; font-weight:normal; padding-bottom:inherit; padding-top:inherit; line-height:inherit; }
          span { font-family:Calibri, Verdana, "sans-serif"; font-size: inherit; font-weight:normal; padding-bottom:inherit; padding-top:inherit; line-height:inherit; color:inherit;}
          div  { font-family:Calibri, Verdana, "sans-serif"; font-size: 11pt; font-weight:normal; padding-bottom:4px; padding-top:0px; line-height:auto; }
          td   { padding:0px; padding-left:4px; padding-right:4px; }
          ul   { padding-bottom:0px; padding-top:0px; margin-top:0px; margin-bottom:0px }
          ol   { padding-bottom:0px; padding-top:0px; margin-top:0px; margin-bottom:0px; }
          li   { padding-bottom:0px; padding-top:0px; margin-top:0px; margin-bottom:0px; }
          body {  position:fixed; top:0px; left:0px; right:0px; }
          span.citation { color:#595959; font-family:Calibri; font-size:9pt; padding-top:0px; padding-bottom:0px; }
          table { border-collapse:collapse; border-spacing: 0px;}
          a     { color:inherit; background:inherit; }
        </style>

        <meta http-equiv="Content-Type" content="text/html; charset=utf-8"/>
        <title>
          <xsl:value-of select="$pageName" />
        </title>
        <meta name="pageDate" content="{$pageDate}" />
        <meta name="pageModifiedDate" content="{$pageModifiedDate}" />
        <meta name="pageLanguage" content="{$pageLanguage}" />
      </head>

      <body style="margin:20px; padding:20px; margin-top:0px; padding-top:4px;">
        <xsl:call-template name="outputPageInfo">
          <xsl:with-param name="pageNode" select="." />
        </xsl:call-template>
        <h1>
          <xsl:apply-templates select="./one:Title/one:OE/one:T" />
        </h1>
        <xsl:apply-templates select="./one:Outline" />

        <xsl:for-each select="./one:Image">
          <xsl:apply-templates select="." />
        </xsl:for-each>
      </body>
    </html>
  </xsl:template>

<!--
	************************************************
	page title
	************************************************
-->
  <xsl:template match="one:Title">
    <xsl:apply-templates select="./*" />
  </xsl:template>

<!--
	************************************************
	utility: format date
	************************************************
-->
  <xsl:template name="dateTimeFormatted">
    <xsl:param name="date" />
    <xsl:value-of select="concat(
																	substring($date, 9, 2), '/',
																	substring($date, 6, 2), '/',
																	substring($date, 1, 4), ' ',
																	substring($date, 12, 8))"/>
  </xsl:template>

<!--
	************************************************
	output page's info
	************************************************
-->
  <xsl:template name="outputPageInfo">
    <xsl:param name="pageNode" />

    <xsl:variable name="createdDate">
      <xsl:call-template name="dateTimeFormatted">
        <xsl:with-param name="date" select="$pageNode/@dateTime" />
      </xsl:call-template>
    </xsl:variable>
    <xsl:variable name="updateDate">
      <xsl:call-template name="dateTimeFormatted">
        <xsl:with-param name="date" select="$pageNode/@lastModifiedTime" />
      </xsl:call-template>
    </xsl:variable>

    <!-- 2017-10-06T08:00:19.000Z -->
    <div style="font-size:9pt; color:gray;">
      <table cellpadding="0" cellspacing="0" border="0" style="border-bottom:1px solid gray; border-collapse:collapse;">
        <tr>
          <td>Page name</td>
          <td>
            <xsl:value-of select="$pageNode/@name"/>
          </td>
        </tr>
        <tr>
          <td>Created</td>
          <td>
            <xsl:value-of select="$createdDate"/>
          </td>
        </tr>
        <tr>
          <td>Updated</td>
          <td>
            <xsl:value-of select="$updateDate"/>
          </td>
        </tr>
      </table>
    </div>
  </xsl:template>

  <!-- 
  ***************************************************************
  main outline divs
  ***************************************************************
  -->
  <xsl:template match="one:Outline">
    <xsl:variable name="width">
      <!-- empiric: use 1.345 instead of 1.33 -->
      <xsl:value-of disable-output-escaping="yes" select="substring-before( number(./one:Size/@width) * 1.345, '.')" />
    </xsl:variable>

    <xsl:variable name="posX">
      <xsl:choose>
        <xsl:when test="$isRightToLeft_Page='true'">
          <xsl:value-of select="0"/>
        </xsl:when>

        <xsl:otherwise>
          <xsl:value-of disable-output-escaping="yes" select="substring-before( format-number(one:Position/@x,'#.##;#.##'), '.')" />
        </xsl:otherwise>

      </xsl:choose>
    </xsl:variable>

    <xsl:variable name="posY">
      <xsl:choose>
        <xsl:when test="$isRightToLeft_Page='true'">
          <xsl:value-of select="0"/>
        </xsl:when>

        <xsl:otherwise>
          <xsl:value-of disable-output-escaping="yes" select="substring-before( format-number(one:Position/@y,'#.##;#.##'), '.')" />
        </xsl:otherwise>
      </xsl:choose>
    </xsl:variable>

    <xsl:variable name="stylePos">
      <xsl:choose>
        <xsl:when test="$isRightToLeft_Page='true'">
          <xsl:value-of select="''"/>
        </xsl:when>

        <xsl:otherwise>
          <xsl:value-of disable-output-escaping="yes" select="concat('; position:absolute; left:', $posX,'px; top:', $posY, 'px;')" />
        </xsl:otherwise>
      </xsl:choose>
    </xsl:variable>

    <xsl:variable name="outline_width">
      <xsl:value-of disable-output-escaping="yes" select="concat($width, 'px;', $stylePos)" />
    </xsl:variable>

    <div style="width:{$outline_width}">
      <xsl:apply-templates select="./*" />
    </div>
  </xsl:template>


  <!--
	************************************************
	one:OEChildren
	************************************************
	-->
  <xsl:template match="one:OEChildren">
    <xsl:param name="nest_level"			select="0" />

    <xsl:variable name="indent"				select="./@indent" />

    <xsl:variable name="htmlIndent">
      <xsl:choose>
        <xsl:when test="$indent">
          <xsl:value-of select="($indent + $nest_level) * 20"/>
        </xsl:when>
        <xsl:otherwise>
          <xsl:value-of select="$nest_level * 20"/>
        </xsl:otherwise>
      </xsl:choose>
    </xsl:variable>

    <xsl:variable name="apos">'</xsl:variable>

    <xsl:for-each select="./one:OE">
      <xsl:variable name="div_id"				select="concat('div_indent_', $nest_level, '_', $indent)" />

      <xsl:variable name="paddBottom0"	select="./@spaceAfter" />
      <xsl:variable name="paddTop0"			select="./@spaceBefore" />
      <xsl:variable name="style1">
        <xsl:call-template name="string-replace-all">
          <xsl:with-param name="text" select="./@style" />
          <xsl:with-param name="replace" select="'&#xA;'" />
          <xsl:with-param name="by" select="''" />
        </xsl:call-template>
      </xsl:variable>

      <xsl:variable name="paddBottom">
        <xsl:choose>
          <xsl:when test="$paddBottom0">
            <xsl:value-of select="$paddBottom0"/>
          </xsl:when>
        </xsl:choose>
      </xsl:variable>

      <xsl:variable name="paddTop">
        <xsl:choose>
          <xsl:when test="$paddTop0">
            <xsl:value-of select="$paddTop0"/>
          </xsl:when>
        </xsl:choose>
      </xsl:variable>


      <xsl:variable name="style">
        <xsl:choose>
          <xsl:when test="string-length($paddBottom)>0 and string-length($paddTop)>0">
            <xsl:value-of select="concat('width:100%; padding-bottom:', $paddBottom, 'px; padding-top:', $paddTop, 'px;', 'padding-left:', $htmlIndent, 'px;', $style1)"/>
          </xsl:when>

          <xsl:when test="string-length($paddBottom)=0 and string-length($paddTop)>0">
            <xsl:value-of select="concat('width:100%; padding-top:', $paddTop, 'px;', 'padding-left:', $htmlIndent, 'px;', $style1)"/>
          </xsl:when>

          <xsl:when test="string-length($paddBottom)>0 and string-length($paddTop)=0">
            <xsl:value-of select="concat('width:100%; padding-bottom:', $paddBottom, 'px;', 'padding-left:', $htmlIndent, 'px;', $style1)"/>
          </xsl:when>

          <xsl:otherwise>
            <xsl:value-of select="concat('width:100%; padding-left:', $htmlIndent, 'px;', $style1)" />
          </xsl:otherwise>
        </xsl:choose>
      </xsl:variable>

      <xsl:choose>
        <xsl:when test="string-length(normalize-space($style))=0">
          <div id="{$div_id}">
            <xsl:apply-templates select="current()">
              <xsl:with-param name="nest_level" select="$nest_level" />
            </xsl:apply-templates>
          </div>
        </xsl:when>

        <xsl:otherwise>
          <div id="{$div_id}" style="{$style}">
            <xsl:apply-templates select="current()">
              <xsl:with-param name="nest_level" select="$nest_level" />
            </xsl:apply-templates>
          </div>
        </xsl:otherwise>
      </xsl:choose>
    </xsl:for-each>
  </xsl:template>


  <!--
	************************************************
	output list item (numbered / bulleted)
	************************************************
	-->
  <xsl:template name="outputListItem" match="one:List">
    <xsl:param name="listNode" />
    <xsl:param name="itemText" />

    <xsl:variable name="number"				select="$listNode/one:Number" />
    <xsl:variable name="bullet"				select="$listNode/one:Bullet" />
    <xsl:variable name="txtNum"				select="number($number/@text)" />

    <xsl:choose>
      <xsl:when test="$number">
        <xsl:value-of select="normalize-space($itemText)" disable-output-escaping="yes"/>
      </xsl:when>

      <xsl:otherwise>
        <xsl:value-of select="normalize-space($itemText)" disable-output-escaping="yes"/>
      </xsl:otherwise>
    </xsl:choose>
  </xsl:template>


  <!--
	************************************************
	one:OE
	************************************************
	-->
  <xsl:template match="one:OE">
    <xsl:param name="nest_level" select="0" />

    <xsl:variable name="listNode" select="./one:List" />
    <xsl:variable name="quickStyleIndex" select="./@quickStyleIndex" />
    <xsl:variable name ="styleNode" select="msxsl:node-set($quickStyleList)/quickStyle[@index=$quickStyleIndex]" />

    <xsl:variable name="quickStyle">
      <xsl:choose>
        <xsl:when test="$styleNode">
          <xsl:value-of select="$styleNode/@style"/>
        </xsl:when>
      </xsl:choose>
    </xsl:variable>

    <!-- is there any list here? -->
    <xsl:choose>
      <xsl:when test="$listNode">
        <xsl:variable name="number"		select="$listNode/one:Number" />
        <xsl:variable name="txt"			select="./one:T" />
        <xsl:variable name="listItemTag">
          <xsl:text>li</xsl:text>
        </xsl:variable>

        <!-- list tag: either <ol> or <ul> -->
        <xsl:variable name="listTag">
          <xsl:choose>
            <xsl:when test="$number">
              <xsl:text>ol</xsl:text>
            </xsl:when>
            <xsl:otherwise>
              <xsl:text>ul</xsl:text>
            </xsl:otherwise>
          </xsl:choose>
        </xsl:variable>

        <xsl:choose>
          <!-- numbered list? output <ol> -->
          <xsl:when test="$number">
            <xsl:variable name="txtNum"				select="number($number/@text)" />
            <xsl:variable name="fontNum"			select="$number/@font" />
            <xsl:variable name="tag" select="concat('&lt;', $listTag, '>')" />
            <xsl:value-of disable-output-escaping="yes" select="$tag"/>

            <!-- *********** output <li value="xx"> ' style=&#34;font-family:', $fontNum, ';&#34;',************* -->
            <xsl:value-of disable-output-escaping="yes" select="concat('&lt;', $listItemTag, ' value=', '&#34;', $txtNum, '&#34;>')" />

            <xsl:call-template name="outputListItem">
              <xsl:with-param name="listNode" select="$listNode" />
              <xsl:with-param name="itemText" select="$txt" />
            </xsl:call-template>
          </xsl:when>

          <!-- bullet ? output <ul> -->
          <xsl:otherwise>
            <xsl:variable name="tag" select="concat('&lt;', $listTag, '>')" />
            <xsl:value-of disable-output-escaping="yes" select="$tag"/>
            <!-- *********** output <li> ************* -->
            <xsl:value-of disable-output-escaping="yes" select="concat('&lt;', $listItemTag,'>')" />

            <xsl:call-template name="outputListItem">
              <xsl:with-param name="listNode" select="$listNode" />
              <xsl:with-param name="itemText" select="$txt" />
            </xsl:call-template>
          </xsl:otherwise>

        </xsl:choose>

        <!-- process list's sub items -->
        <xsl:apply-templates select="./one:OEChildren">
          <xsl:with-param name="nest_level" select="1 + $nest_level" />
        </xsl:apply-templates>

        <xsl:apply-templates select="./one:Table" />

        <!-- close the list item tag -->
        <xsl:value-of disable-output-escaping="yes" select="concat('&lt;/', $listItemTag,'>')" />
        <!-- close the list tag -->
        <xsl:value-of disable-output-escaping="yes" select="concat('&lt;/', $listTag, '>')"/>
      </xsl:when>

      <!-- no list: process all sub items -->
      <xsl:otherwise>
        <xsl:variable name="style0" >
          <xsl:call-template name="string-replace-all">
            <xsl:with-param name="text" select="./@style" />
            <xsl:with-param name="replace" select="'&#xA;'" />
            <xsl:with-param name="by" select="''" />
          </xsl:call-template>
        </xsl:variable>

        <xsl:variable name="alignment" select="./@alignment" />

        <xsl:variable name="style">
          <xsl:choose>
            <xsl:when test="$alignment='right'">
              <xsl:value-of select="concat('width:100%; float:right; display:inline; text-align:right;', $style0)"/>
            </xsl:when>
            <xsl:otherwise>
              <xsl:value-of select="$style0"/>
            </xsl:otherwise>
          </xsl:choose>
        </xsl:variable>

        <xsl:choose>
          <xsl:when test="string-length($style)>0">
            <span style="{$style}">
              <xsl:apply-templates />
            </span>
          </xsl:when>

          <!-- ****** no style defined -->
          <xsl:otherwise>
            <xsl:choose>
              <xsl:when test="$quickStyle">
                <span style="{$quickStyle}">
                  <xsl:apply-templates>
                    <xsl:with-param name="nest_level" select="1 + $nest_level" />
                  </xsl:apply-templates>
                </span>
              </xsl:when>

              <xsl:otherwise>
                <span>
                  <xsl:apply-templates>
                    <xsl:with-param name="nest_level" select="1 + $nest_level" />
                  </xsl:apply-templates>
                </span>
              </xsl:otherwise>
            </xsl:choose>
          </xsl:otherwise>
          <!-- ****** end of : no style defined -->
        </xsl:choose>

      </xsl:otherwise>
    </xsl:choose>
  </xsl:template>

  <!--
	************************************************
	one:T (simple text)
	************************************************
	-->
  <xsl:template match="one:T" >
    <xsl:variable name="styleAttrib">
      <xsl:call-template name="string-replace-all">
        <xsl:with-param name="text" select="./@style" />
        <xsl:with-param name="replace" select="'&#xA;'" />
        <xsl:with-param name="by" select="''" />
      </xsl:call-template>
    </xsl:variable>

    <xsl:choose>
      <xsl:when test="string-length($styleAttrib)>0">
        <span style="{$styleAttrib}">
          <xsl:value-of select="." disable-output-escaping="yes" />
        </span>
      </xsl:when>

      <xsl:otherwise>
        <xsl:value-of select="." disable-output-escaping="yes" />
      </xsl:otherwise>
    </xsl:choose>
  </xsl:template>

  <!--
	************************************************
	one:Image
	************************************************
	-->
  <xsl:template match="one:Image">
    <xsl:variable name="imgWidth"		select="substring-before( number(./one:Size/@width) * 1.33, '.')"/>
    <xsl:variable name="imgHeight"	select="substring-before( number(./one:Size/@height) * 1.33, '.')"/>
    <xsl:variable name="imgData"		select="./one:Data" />
    <xsl:variable name="oneFormat"	select="./@format" />
    <xsl:variable name="htmlformat">
      <xsl:choose>
        <xsl:when test="$oneFormat='png'">
          <xsl:text>data:image/png;base64</xsl:text>
        </xsl:when>
        <xsl:otherwise>
          <xsl:text>data:image/jpg;base64</xsl:text>
        </xsl:otherwise>
      </xsl:choose>
    </xsl:variable>

    <xsl:variable name="htmlWidth">
      <xsl:choose>
        <xsl:when test="$imgWidth">
          <xsl:value-of select="$imgWidth"/>
        </xsl:when>
        <xsl:otherwise>
          <xsl:text>96%</xsl:text>
        </xsl:otherwise>
      </xsl:choose>
    </xsl:variable>

    <xsl:variable name="htmlHeight">
      <xsl:choose>
        <xsl:when test="$imgHeight">
          <xsl:value-of select="$imgHeight"/>
        </xsl:when>
        <xsl:otherwise>
          <xsl:text>auto</xsl:text>
        </xsl:otherwise>
      </xsl:choose>
    </xsl:variable>


    <img width="{$htmlWidth}" height="{$htmlHeight}" src="{$htmlformat}, {$imgData}"/>
  </xsl:template>

  <!--
	************************************************
	one:Table
	************************************************
	-->
  <xsl:template match="one:Table">
    <xsl:param name="nest_level"			select="0" />

    <xsl:variable name="showBorders" select="./@bordersVisible" />
    <xsl:variable name ="htmlBorders">
      <xsl:choose>
        <xsl:when test="$showBorders='true'">
          <xsl:text>1</xsl:text>
        </xsl:when>
        <xsl:otherwise>
          <xsl:text>0</xsl:text>
        </xsl:otherwise>
      </xsl:choose>
    </xsl:variable>

    <xsl:variable name="tableWidth" select ="substring-before( number(sum(./one:Columns/one:Column/@width) * 1.33), '.')" />

    <xsl:choose>
      <xsl:when test="$showBorders=1">
        <table border="{$htmlBorders}" cellpadding="0" cellspacing="0" style="width:{$tableWidth}px; border:0.5px solid lightgray;">
          <xsl:apply-templates />
        </table>
      </xsl:when>
      <xsl:otherwise>
        <table border="{$htmlBorders}" cellpadding="0" cellspacing="0" style="width:{$tableWidth}px;">
          <xsl:apply-templates />
        </table>
      </xsl:otherwise>
    </xsl:choose>
  </xsl:template>

  <!--
	************************************************
	one:Columns
	************************************************
	-->
  <xsl:template match="one:Columns">
    <tr>
      <!-- empty column to show left border !-->
      <td style="width:0px; height:0px;font-size:0px; padding:0px; border:0px solid transparent;background-color: transparent;" />

      <xsl:for-each select="./one:Column">
        <xsl:variable name="width" select="substring-before( number(./@width) * 1.33, '.')" />
        <td style="width:{$width}px; height:0px;font-size:0px; padding:0px;border:0px solid transparent;background-color: transparent;opacity:0;" />
      </xsl:for-each>
    </tr>
  </xsl:template>

  <!--
	************************************************
	one:Row
	************************************************
	-->
  <xsl:template match="one:Row" >
    <tr>
      <!-- empty column to show left border !-->
      <td style="width:0px; height:0px;font-size:0px; padding:0px; border:0px none white;" />

      <xsl:for-each select="./one:Cell" >
        <xsl:variable name="shading" select="./@shadingColor" />
        <xsl:choose>
          <xsl:when test="string-length(normalize-space($shading))=0">
            <!--<td style="white-space:pre-wrap;"><xsl:apply-templates /></td>-->
            <td>
              <xsl:apply-templates />
            </td>
          </xsl:when>

          <xsl:otherwise>
            <!--<td style="background:{$shading};white-space:pre-wrap;"><xsl:apply-templates /></td>-->
            <td style="background:{$shading};">
              <xsl:apply-templates />
            </td>
          </xsl:otherwise>
        </xsl:choose>

      </xsl:for-each>
    </tr>
  </xsl:template>

<!--
	************************************************
	utility: replace
	************************************************
-->
  <!-- src: https://stackoverflow.com/questions/3067113/xslt-string-replace -->
  <xsl:template name="string-replace-all">
    <xsl:param name="text" />
    <xsl:param name="replace" />
    <xsl:param name="by" />
    <xsl:choose>
      <xsl:when test="$text = '' or $replace = ''or not($replace)" >
        <!-- Prevent this routine from hanging -->
        <xsl:value-of select="$text" />
      </xsl:when>
      <xsl:when test="contains($text, $replace)">
        <xsl:value-of select="substring-before($text,$replace)" />
        <xsl:value-of select="$by" />
        <xsl:call-template name="string-replace-all">
          <xsl:with-param name="text" select="substring-after($text,$replace)" />
          <xsl:with-param name="replace" select="$replace" />
          <xsl:with-param name="by" select="$by" />
        </xsl:call-template>
      </xsl:when>
      <xsl:otherwise>
        <xsl:value-of select="$text" />
      </xsl:otherwise>
    </xsl:choose>
  </xsl:template>

</xsl:stylesheet>
