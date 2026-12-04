/**
 * Build process for YetAnotherForum.NET
 *
 * Don't know where to start?
 * Try: http://24ways.org/2013/grunt-is-not-weird-and-hard/
 */

const webpackConfig = require('./webpack.config.js');
const sass = require('sass');

module.exports = function (grunt) {
	require('@lodder/time-grunt')(grunt);
    // CONFIGURATION
    grunt.initConfig({
        pkg: grunt.file.readJSON('package.json'),

        webpack: {
	        main: webpackConfig
        },

        copy: {
	        bootstrap: {
		        files: [
			        { expand: true, src: '**/*.scss', cwd: 'node_modules/bootstrap/scss', dest: 'Content/bootstrap/' }
		        ]
	        },
            bootswatchThemes: {
                files: [
                    { expand: true, src: '**/*.scss', cwd: 'node_modules/@w8tcha/bootswatch/dist', dest: 'Content/Themes/' }
                ]
            },

            fontAwesome: {
	            files: [
		            {
			            expand: true,
			            src: '**/*.*',
			            cwd: 'node_modules/@fortawesome/fontawesome-free/webfonts',
			            dest: 'Content/webfonts/'
		            }
	            ]
            },
            flagIcons: {
                files: [
                    {
                        expand: true,
                        src: '**/*.scss',
                        cwd: 'node_modules/flag-icons/sass',
                        dest: 'Content/flag-icons/'
                    },
                    {
                        expand: true,
                        src: '**/*.svg',
                        cwd: 'node_modules/flag-icons/flags',
                        dest: 'Content/flags/'
                    }
                ]
            },
            SCEditor: {
	            files: [
		            {
			            expand: true,
			            src: 'sceditor.min.css', // the content styles of the editor are in forum.css
			            cwd: 'node_modules/@yafnet/sceditor/dist',
			            dest: 'Content/'
		            }, 
					{
			            expand: true,
			            src: '**/*.js',
			            cwd: 'node_modules/@yafnet/sceditor/dist/languages/',
			            dest: 'Scripts/sceditor/languages/'
		            }, 
					{
			            expand: true,
			            src: 'sceditor.min.js',
			            cwd: 'node_modules/@yafnet/sceditor/dist',
			            dest: 'Scripts/sceditor/'
		            }
	            ]
            }
        },

        replace: {
            flagIcons: {
                options: {
                    usePrefix: false,
                    patterns: [
                        {
                            match: '../flags',
                            replacement: 'flags'
                        }
                    ]
                },
                files: [
                    {
                        expand: true,
                        flatten: true,
                        src: ['Content/flag-icons/_variables.scss'],
                        dest: 'Content/flag-icons/'
                    }
                ]
            },
            version: {
	            options: {
		            patterns: [
			            {
				            match: /Version>([\d.]+)<\//,
				            replacement: 'Version><%= pkg.version%></'
			            },
			            {
				            match: /AssemblyVersion>([\d.]+)<\//,
				            replacement: 'AssemblyVersion><%= pkg.version%></'
			            },
			            {
				            match: /FileVersion>([\d.]+)<\//,
				            replacement: 'FileVersion><%= pkg.version%></'
			            },
			            {
				            match: /AssemblyInformationalVersion\("[\d.]+"\)/,
				            replacement: 'AssemblyInformationalVersion("<%= pkg.version%>")'
			            },
			            {
				            match: /AssemblyVersion\("[\d.]+"\)/,
				            replacement: 'AssemblyVersion("<%= pkg.version%>.0")'
			            },
			            {
				            match: /AssemblyFileVersion\("[\d.]+"\)/,
				            replacement: 'AssemblyFileVersion("<%= pkg.version%>.0")'
			            }
		            ]
	            },
	            files: [
		            {
			            expand: true,
			            flatten: true,
			            src: ['../GlobalAssemblyInfo.cs'],
			            dest: '../'
		            }, {
			            expand: true,
			            flatten: true,
			            src: ['../ServiceStack/Directory.Build.props'],
			            dest: '../ServiceStack/'
		            }
	            ]
            }
        },

        shell: {
            translateLanguages: {
	            command: [
		            '@echo off',
		            'yaf-langmgr %CD%\\languages\\ -translateGoogle'
	            ].join('&&')
            },
            emailTemplates: {
                command: [
                    '@echo off',
                    'echo Build cerulean theme email template',
                    'bootstrap-email -f Resources/EmailTemplate.html -d Content/Themes/cerulean/EmailTemplate.html -c Content/Themes/cerulean/bootstrap_email.json',
                    'echo Build cosmo theme email template',
                    'bootstrap-email -f Resources/EmailTemplate.html -d Content/Themes/cosmo/EmailTemplate.html -c Content/Themes/cosmo/bootstrap_email.json',
                    'echo Build cyborg theme email template',
                    'bootstrap-email -f Resources/EmailTemplate.html -d Content/Themes/cyborg/EmailTemplate.html -c Content/Themes/cyborg/bootstrap_email.json',
                    'echo Build darkly theme email template',
                    'bootstrap-email -f Resources/EmailTemplate.html -d Content/Themes/darkly/EmailTemplate.html -c Content/Themes/darkly/bootstrap_email.json',
                    'echo Build flatly theme email template',
                    'bootstrap-email -f Resources/EmailTemplate.html -d Content/Themes/flatly/EmailTemplate.html -c Content/Themes/flatly/bootstrap_email.json',
                    'echo Build journal theme email template',
                    'bootstrap-email -f Resources/EmailTemplate.html -d Content/Themes/journal/EmailTemplate.html -c Content/Themes/journal/bootstrap_email.json',
                    'echo Build litera theme email template',
                    'bootstrap-email -f Resources/EmailTemplate.html -d Content/Themes/litera/EmailTemplate.html -c Content/Themes/litera/bootstrap_email.json',
                    'echo Build lumen theme email template',
                    'bootstrap-email -f Resources/EmailTemplate.html -d Content/Themes/lumen/EmailTemplate.html -c Content/Themes/lumen/bootstrap_email.json',
                    'echo Build lux theme email template',
                    'bootstrap-email -f Resources/EmailTemplate.html -d Content/Themes/lux/EmailTemplate.html -c Content/Themes/lux/bootstrap_email.json',
                    'echo Build materia theme email template',
                    'bootstrap-email -f Resources/EmailTemplate.html -d Content/Themes/materia/EmailTemplate.html -c Content/Themes/materia/bootstrap_email.json',
                    'echo Build minty theme email template',
                    'bootstrap-email -f Resources/EmailTemplate.html -d Content/Themes/minty/EmailTemplate.html -c Content/Themes/minty/bootstrap_email.json',
                    'echo Build morph theme email template',
                    'bootstrap-email -f Resources/EmailTemplate.html -d Content/Themes/morph/EmailTemplate.html -c Content/Themes/morph/bootstrap_email.json',
                    'echo Build pulse theme email template',
                    'bootstrap-email -f Resources/EmailTemplate.html -d Content/Themes/pulse/EmailTemplate.html -c Content/Themes/pulse/bootstrap_email.json',
                    'echo Build quartz theme email template',
                    'bootstrap-email -f Resources/EmailTemplate.html -d Content/Themes/quartz/EmailTemplate.html -c Content/Themes/quartz/bootstrap_email.json',
                    'echo Build sandstone theme email template',
                    'bootstrap-email -f Resources/EmailTemplate.html -d Content/Themes/sandstone/EmailTemplate.html -c Content/Themes/sandstone/bootstrap_email.json',
                    'echo Build simplex theme email template',
                    'bootstrap-email -f Resources/EmailTemplate.html -d Content/Themes/simplex/EmailTemplate.html -c Content/Themes/simplex/bootstrap_email.json',
                    'echo Build sketchy theme email template',
                    'bootstrap-email -f Resources/EmailTemplate.html -d Content/Themes/sketchy/EmailTemplate.html -c Content/Themes/sketchy/bootstrap_email.json',
                    'echo Build slate theme email template',
                    'bootstrap-email -f Resources/EmailTemplate.html -d Content/Themes/slate/EmailTemplate.html -c Content/Themes/slate/bootstrap_email.json',
                    'echo Build solar theme email template',
                    'bootstrap-email -f Resources/EmailTemplate.html -d Content/Themes/solar/EmailTemplate.html -c Content/Themes/solar/bootstrap_email.json',
                    'echo Build spacelab theme email template',
                    'bootstrap-email -f Resources/EmailTemplate.html -d Content/Themes/spacelab/EmailTemplate.html -c Content/Themes/spacelab/bootstrap_email.json',
                    'echo Build superhero theme email template',
                    'bootstrap-email -f Resources/EmailTemplate.html -d Content/Themes/superhero/EmailTemplate.html -c Content/Themes/superhero/bootstrap_email.json',
                    'echo Build united theme email template',
                    'bootstrap-email -f Resources/EmailTemplate.html -d Content/Themes/united/EmailTemplate.html -c Content/Themes/united/bootstrap_email.json',
                    'echo Build vapor theme email template',
                    'bootstrap-email -f Resources/EmailTemplate.html -d Content/Themes/vapor/EmailTemplate.html -c Content/Themes/vapor/bootstrap_email.json',
                    'echo Build yaf theme email template',
                    'bootstrap-email -f Resources/EmailTemplate.html -d Content/Themes/yaf/EmailTemplate.html -c Content/Themes/yaf/bootstrap_email.json',
                    'echo Build yeti theme email template',
                    'bootstrap-email -f Resources/EmailTemplate.html -d Content/Themes/yeti/EmailTemplate.html -c Content/Themes/yeti/bootstrap_email.json',
                    'echo Build zephyr theme email template',
                    'bootstrap-email -f Resources/EmailTemplate.html -d Content/Themes/zephyr/EmailTemplate.html -c Content/Themes/zephyr/bootstrap_email.json',
                    'echo Build brite theme email template',
                    'bootstrap-email -f Resources/EmailTemplate.html -d Content/Themes/brite/EmailTemplate.html -c Content/Themes/brite/bootstrap_email.json',
                    'rmdir .sass-cache /s /q'
                ].join('&&')
            },
            emailDigestTemplates: {
                command: [
                    '@echo off',
                    'echo Build cerulean theme digest email template',
                    'bootstrap-email -f Resources/DigestTopicTemplate.html -d Content/Themes/cerulean/DigestTopicTemplate.html  -c Content/Themes/cerulean/bootstrap_email-digest.json',
                    'echo Build cosmo theme digest email template',
                    'bootstrap-email -f Resources/DigestTopicTemplate.html -d Content/Themes/cosmo/DigestTopicTemplate.html -c Content/Themes/cosmo/bootstrap_email-digest.json',
                    'echo Build cyborg theme digest email template',
                    'bootstrap-email -f Resources/DigestTopicTemplate.html -d Content/Themes/cyborg/DigestTopicTemplate.html -c Content/Themes/cyborg/bootstrap_email-digest.json',
                    'echo Build darkly theme digest email template',
                    'bootstrap-email -f Resources/DigestTopicTemplate.html -d Content/Themes/darkly/DigestTopicTemplate.html -c Content/Themes/darkly/bootstrap_email-digest.json',
                    'echo Build flatly theme digest email template',
                    'bootstrap-email -f Resources/DigestTopicTemplate.html -d Content/Themes/flatly/DigestTopicTemplate.html -c Content/Themes/flatly/bootstrap_email-digest.json',
                    'echo Build journal theme digest email template',
                    'bootstrap-email -f Resources/DigestTopicTemplate.html -d Content/Themes/journal/DigestTopicTemplate.html -c Content/Themes/journal/bootstrap_email-digest.json',
                    'echo Build litera theme digest email template',
                    'bootstrap-email -f Resources/DigestTopicTemplate.html -d Content/Themes/litera/DigestTopicTemplate.html -c Content/Themes/litera/bootstrap_email-digest.json',
                    'echo Build lumen theme digest email template',
                    'bootstrap-email -f Resources/DigestTopicTemplate.html -d Content/Themes/lumen/DigestTopicTemplate.html -c Content/Themes/lumen/bootstrap_email-digest.json',
                    'echo Build lux theme digest email template',
                    'bootstrap-email -f Resources/DigestTopicTemplate.html -d Content/Themes/lux/DigestTopicTemplate.html -c Content/Themes/lux/bootstrap_email-digest.json',
                    'echo Build materia theme digest email template',
                    'bootstrap-email -f Resources/DigestTopicTemplate.html -d Content/Themes/materia/DigestTopicTemplate.html -c Content/Themes/materia/bootstrap_email-digest.json',
                    'echo Build minty theme digest email template',
                    'bootstrap-email -f Resources/DigestTopicTemplate.html -d Content/Themes/minty/DigestTopicTemplate.html -c Content/Themes/minty/bootstrap_email-digest.json',
                    'echo Build morph theme digest email template',
                    'bootstrap-email -f Resources/DigestTopicTemplate.html -d Content/Themes/morph/DigestTopicTemplate.html -c Content/Themes/morph/bootstrap_email-digest.json',
                    'echo Build pulse theme digest email template',
                    'bootstrap-email -f Resources/DigestTopicTemplate.html -d Content/Themes/pulse/DigestTopicTemplate.html -c Content/Themes/pulse/bootstrap_email-digest.json',
                    'echo Build quartz theme digest email template',
                    'bootstrap-email -f Resources/DigestTopicTemplate.html -d Content/Themes/quartz/DigestTopicTemplate.html -c Content/Themes/quartz/bootstrap_email-digest.json',
                    'echo Build sandstone theme digest email template',
                    'bootstrap-email -f Resources/DigestTopicTemplate.html -d Content/Themes/sandstone/DigestTopicTemplate.html -c Content/Themes/sandstone/bootstrap_email-digest.json',
                    'echo Build simplex theme digest email template',
                    'bootstrap-email -f Resources/DigestTopicTemplate.html -d Content/Themes/simplex/DigestTopicTemplate.html -c Content/Themes/simplex/bootstrap_email-digest.json',
                    'echo Build sketchy theme digest email template',
                    'bootstrap-email -f Resources/DigestTopicTemplate.html -d Content/Themes/sketchy/DigestTopicTemplate.html -c Content/Themes/sketchy/bootstrap_email-digest.json',
                    'echo Build slate theme digest email template',
                    'bootstrap-email -f Resources/DigestTopicTemplate.html -d Content/Themes/slate/DigestTopicTemplate.html -c Content/Themes/slate/bootstrap_email-digest.json',
                    'echo Build solar theme digest email template',
                    'bootstrap-email -f Resources/DigestTopicTemplate.html -d Content/Themes/solar/DigestTopicTemplate.html -c Content/Themes/solar/bootstrap_email-digest.json',
                    'echo Build spacelab theme digest email template',
                    'bootstrap-email -f Resources/DigestTopicTemplate.html -d Content/Themes/spacelab/DigestTopicTemplate.html -c Content/Themes/spacelab/bootstrap_email-digest.json',
                    'echo Build superhero theme digest email template',
                    'bootstrap-email -f Resources/DigestTopicTemplate.html -d Content/Themes/superhero/DigestTopicTemplate.html -c Content/Themes/superhero/bootstrap_email-digest.json',
                    'echo Build united theme digest email template',
                    'bootstrap-email -f Resources/DigestTopicTemplate.html -d Content/Themes/united/DigestTopicTemplate.html -c Content/Themes/united/bootstrap_email-digest.json',
                    'echo Build vapor theme digest email template',
                    'bootstrap-email -f Resources/DigestTopicTemplate.html -d Content/Themes/vapor/DigestTopicTemplate.html -c Content/Themes/vapor/bootstrap_email-digest.json',
                    'echo Build yaf theme digest email template',
                    'bootstrap-email -f Resources/DigestTopicTemplate.html -d Content/Themes/yaf/DigestTopicTemplate.html -c Content/Themes/yaf/bootstrap_email-digest.json',
                    'echo Build yeti theme digest email template',
                    'bootstrap-email -f Resources/DigestTopicTemplate.html -d Content/Themes/yeti/DigestTopicTemplate.html -c Content/Themes/yeti/bootstrap_email-digest.json',
                    'echo Build zephyr theme digest email template',
                    'bootstrap-email -f Resources/DigestTopicTemplate.html -d Content/Themes/zephyr/DigestTopicTemplate.html -c Content/Themes/zephyr/bootstrap_email-digest.json',
                    'echo Build brite theme digest email template',
                    'bootstrap-email -f Resources/DigestTopicTemplate.html -d Content/Themes/brite/DigestTopicTemplate.html -c Content/Themes/brite/bootstrap_email-digest.json',
                    'rmdir .sass-cache /s /q'
                ].join('&&')
            }
        },

        // Minimize JS
        uglify: {
            themeSelector: {
	            options: {
		            sourceMap: false,
		            output: { beautify: true },
		            mangle: false,
		            compress: false
	            },
	            src: [
		            'Scripts/forum/color-modes.js'
	            ],
	            dest: 'Scripts/themeSelector.min.js'
	           
            },
            installWizard: {
                options: {
                    sourceMap: false,
                    output: { beautify: true },
                    mangle: false,
                    compress: false
                },
                src: [
                    'node_modules/bootstrap/dist/js/bootstrap.bundle.js',
                    'Scripts/forum/InstallWizard.js'
                ],
                dest: 'Scripts/InstallWizard.comb.js'
            },

            yafEditor: {
                options: {
                    sourceMap: false,
                    output: { beautify: true },
                    mangle: false,
                    compress: false
                },
                src: [
                    'Scripts/editor/editor.js',
                    'Scripts/editor/autoCloseTags.js',
                    'Scripts/editor/mentions.js'
                ],
                dest: 'Scripts/editor/editor.comb.js'
            },

            forumExtensions: {
                options: {
                    sourceMap: false,
                    output: { beautify: true },
                    mangle: false,
                    compress: false
                },
                src: [
                    'node_modules/bootstrap/dist/js/bootstrap.bundle.js',
                    'node_modules/@w8tcha/bootbox/dist/bootbox.iife.js',
                    'node_modules/@w8tcha/dark-editable/dist/dark-editable.iife.js',
                    'node_modules/@w8tcha/bootstrap-notify/dist/bootstrap-notify.iife.js',
                    'Scripts/forum/bootstrap-touchspin.js',
                    'Scripts/choices/assets/scripts/choices.js',
                    'node_modules/@w8tcha/bs5-lightbox/dist/bs5-lightbox.iife.js',
                    'Scripts/forum/yaf.hoverCard.js',
                    'Scripts/prism.js',
                    'node_modules/long-press-event/src/long-press-event.js',
                    'Scripts/forum/yaf.Utilities.js',
                    'Scripts/forum/yaf.Album.js',
                    'Scripts/forum/yaf.Attachments.js',
                    'Scripts/forum/yaf.Notify.js',
                    'Scripts/forum/yaf.SearchResults.js',
                    'Scripts/forum/yaf.SimilarTitles.js',
                    'Scripts/forum/yaf.Paging.js',
                    'Scripts/forum/yaf.Main.js',
                    'Scripts/forum/yaf.contextMenu.js'
                ],
                dest: 'Scripts/forumExtensions.js'
            },
            forumExtensionsDnn: {
                options: {
                    sourceMap: false,
                    output: { beautify: true },
                    mangle: false,
                    compress: false
                },
                src: [
	                'node_modules/@w8tcha/bootbox/dist/bootbox.iife.js',
                    'node_modules/@w8tcha/dark-editable/dist/dark-editable.iife.js',
                    'node_modules/@w8tcha/bootstrap-notify/dist/bootstrap-notify.iife.js',
                    'Scripts/forum/bootstrap-touchspin.js',
                    'Scripts/choices/assets/scripts/choices.js',
	                'node_modules/@w8tcha/bs5-lightbox/dist/bs5-lightbox.iife.js',
                    'Scripts/forum/yaf.hoverCard.js',
                    'Scripts/prism.js',
                    'node_modules/long-press-event/src/long-press-event.js',
                    'Scripts/forum/yaf.Utilities.js',
                    'Scripts/forum/yaf.Album.js',
                    'Scripts/forum/yaf.Attachments.js',
                    'Scripts/forum/yaf.Notify.js',
                    'Scripts/forum/yaf.SearchResults.js',
                    'Scripts/forum/yaf.SimilarTitles.js',
                    'Scripts/forum/yaf.Paging.js',
                    'Scripts/forum/yaf.Main.js',
                    'Scripts/forum/yaf.contextMenu.js'
                ],
                dest: 'Scripts/forumExtensionsDnn.js'
            },
            forumAdminExtensions: {
                options: {
                    sourceMap: false,
                    output: { beautify: true },
                    mangle: false,
                    compress: false
                },
                src: [
                    'node_modules/bootstrap/dist/js/bootstrap.bundle.js',
                    'node_modules/@w8tcha/bootbox/dist/bootbox.iife.js',
                    'node_modules/@w8tcha/dark-editable/dist/dark-editable.iife.js',
                    'node_modules/@w8tcha/bootstrap-notify/dist/bootstrap-notify.iife.js',
                    'Scripts/forum/bootstrap-touchspin.js',
                    'Scripts/choices/assets/scripts/choices.js',
                    'node_modules/@w8tcha/bs5-lightbox/dist/bs5-lightbox.iife.js',
                    'Scripts/forum/yaf.hoverCard.js',
                    'Scripts/prism.js',
                    'node_modules/long-press-event/src/long-press-event.js',
                    'Scripts/forum/yaf.Utilities.js',
                    'Scripts/forum/yaf.Album.js',
                    'Scripts/forum/yaf.Notify.js',
                    'Scripts/forum/yaf.Paging.js',
                    'Scripts/forum/yaf.Main.js',
                    'Scripts/forum/yaf.contextMenu.js'
                ],
                dest: 'Scripts/ForumAdminExtensions.js'
            },
            forumAdminExtensionsDnn: {
                options: {
                    sourceMap: false,
                    output: { beautify: true },
                    mangle: false,
                    compress: false
                },
                src: [
	                'node_modules/@w8tcha/bootbox/dist/bootbox.iife.js',
                    'node_modules/@w8tcha/bootstrap-notify/dist/bootstrap-notify.iife.js',
                    'node_modules/@w8tcha/dark-editable/dist/dark-editable.iife.js',
                    'Scripts/forum/bootstrap-touchspin.js',
                    'Scripts/choices/assets/scripts/choices.js',
	                'node_modules/@w8tcha/bs5-lightbox/dist/bs5-lightbox.iife.js',
                    'Scripts/forum/yaf.hoverCard.js',
                    'Scripts/prism.js',
                    'node_modules/long-press-event/src/long-press-event.js',
                    'Scripts/forum/yaf.Utilities.js',
                    'Scripts/forum/yaf.Album.js',
                    'Scripts/forum/yaf.Notify.js',
                    'Scripts/forum/yaf.Paging.js',
                    'Scripts/forum/yaf.Main.js',
                    'Scripts/forum/yaf.contextMenu.js'
                ],
                dest: 'Scripts/ForumAdminExtensionsDnn.js'
            },
            minify: {
                files: {
                    "Scripts/themeSelector.min.js": 'Scripts/themeSelector.min.js',
                    "Scripts/editor/editor.min.js": 'Scripts/editor/editor.comb.js',
                    "Scripts/InstallWizard.comb.min.js": 'Scripts/InstallWizard.comb.js',
                    "Scripts/fileUploader.min.js": 'Scripts/fileUploader.js',
                    "Scripts/forumExtensions.min.js": 'Scripts/forumExtensions.js',
                    "Scripts/forumExtensionsDnn.min.js": 'Scripts/forumExtensionsDnn.js',
                    "Scripts/forumAdminExtensions.min.js": 'Scripts/forumAdminExtensions.js',
                    "Scripts/forumAdminExtensionsDnn.min.js": 'Scripts/forumAdminExtensionsDnn.js'

                }
            }
        },

        sass: {
	        options: {
		        implementation: sass,
                sourceMap: false,
                api: 'modern',
                silenceDeprecations: ['color-functions', 'global-builtin', 'import','legacy-js-api', 'if-function']
	        },
            installWizard: {
                files: {
                    "Content/InstallWizard.css": 'Content/InstallWizard.scss'
                }
            },
            forum: {
                files: {
                    "Content/forum.css": 'Content/forum.scss'
                }
            },
            forumAdmin: {
                files: {
                    "Content/forum-admin.css": 'Content/forum-admin.scss'
                }
            },
            themes: {
                files: {
                    "Content/Themes/brite/bootstrap-forum.css": 'Content/Themes/brite/bootstrap-forum.scss',
                    "Content/Themes/zephyr/bootstrap-forum.css": 'Content/Themes/zephyr/bootstrap-forum.scss',
                    "Content/Themes/yaf/bootstrap-forum.css": 'Content/Themes/yaf/bootstrap-forum.scss',
                    "Content/Themes/yeti/bootstrap-forum.css": 'Content/Themes/yeti/bootstrap-forum.scss',
                    "Content/Themes/vapor/bootstrap-forum.css": 'Content/Themes/vapor/bootstrap-forum.scss',
                    "Content/Themes/united/bootstrap-forum.css": 'Content/Themes/united/bootstrap-forum.scss',
                    "Content/Themes/superhero/bootstrap-forum.css": 'Content/Themes/superhero/bootstrap-forum.scss',
                    "Content/Themes/spacelab/bootstrap-forum.css": 'Content/Themes/spacelab/bootstrap-forum.scss',
                    "Content/Themes/solar/bootstrap-forum.css": 'Content/Themes/solar/bootstrap-forum.scss',
                    "Content/Themes/slate/bootstrap-forum.css": 'Content/Themes/slate/bootstrap-forum.scss',
                    "Content/Themes/sketchy/bootstrap-forum.css": 'Content/Themes/sketchy/bootstrap-forum.scss',
                    "Content/Themes/simplex/bootstrap-forum.css": 'Content/Themes/simplex/bootstrap-forum.scss',
                    "Content/Themes/sandstone/bootstrap-forum.css": 'Content/Themes/sandstone/bootstrap-forum.scss',
                    "Content/Themes/quartz/bootstrap-forum.css": 'Content/Themes/quartz/bootstrap-forum.scss',
                    "Content/Themes/pulse/bootstrap-forum.css": 'Content/Themes/pulse/bootstrap-forum.scss',
                    "Content/Themes/morph/bootstrap-forum.css": 'Content/Themes/morph/bootstrap-forum.scss',
                    "Content/Themes/minty/bootstrap-forum.css": 'Content/Themes/minty/bootstrap-forum.scss',
                    "Content/Themes/materia/bootstrap-forum.css": 'Content/Themes/materia/bootstrap-forum.scss',
                    "Content/Themes/lux/bootstrap-forum.css": 'Content/Themes/lux/bootstrap-forum.scss',
                    "Content/Themes/lumen/bootstrap-forum.css": 'Content/Themes/lumen/bootstrap-forum.scss',
                    "Content/Themes/litera/bootstrap-forum.css": 'Content/Themes/litera/bootstrap-forum.scss',
                    "Content/Themes/journal/bootstrap-forum.css": 'Content/Themes/journal/bootstrap-forum.scss',
                    "Content/Themes/flatly/bootstrap-forum.css": 'Content/Themes/flatly/bootstrap-forum.scss',
                    "Content/Themes/darkly/bootstrap-forum.css": 'Content/Themes/darkly/bootstrap-forum.scss',
                    "Content/Themes/cyborg/bootstrap-forum.css": 'Content/Themes/cyborg/bootstrap-forum.scss',
                    "Content/Themes/cosmo/bootstrap-forum.css": 'Content/Themes/cosmo/bootstrap-forum.scss',
                    "Content/Themes/cerulean/bootstrap-forum.css": 'Content/Themes/cerulean/bootstrap-forum.scss'
                }
            }
        },

        postcss: {
            options: {
                map: false,
                processors: [
                    require('autoprefixer')({ overrideBrowserslist: 'last 2 versions' })
                ]
            },
            installWizard: {
                src: 'Content/InstallWizard.css'
            },
            forum: {
                src: 'Content/forum.css'
            },
            forumAdmin: {
                src: 'Content/forum-admin.css'
            },
            themes: {
                src: 'Content/Themes/**/*.css'
            }
        },

        // CSS Minify
        cssmin: {
            other: {
                files: {
                    "Content/InstallWizard.min.css": 'Content/InstallWizard.css',
                    "Content/forum.min.css": 'Content/forum.css',
                    "Content/forum-admin.min.css": 'Content/forum-admin.css'
                }
            },
            themes: {
                files: {
                    "Content/Themes/brite/bootstrap-forum.min.css": 'Content/Themes/brite/bootstrap-forum.css',
                    "Content/Themes/zephyr/bootstrap-forum.min.css": 'Content/Themes/zephyr/bootstrap-forum.css',
                    "Content/Themes/yaf/bootstrap-forum.min.css": 'Content/Themes/yaf/bootstrap-forum.css',
                    "Content/Themes/yeti/bootstrap-forum.min.css": 'Content/Themes/yeti/bootstrap-forum.css',
                    "Content/Themes/vapor/bootstrap-forum.min.css": 'Content/Themes/vapor/bootstrap-forum.css',
                    "Content/Themes/united/bootstrap-forum.min.css": 'Content/Themes/united/bootstrap-forum.css',
                    "Content/Themes/superhero/bootstrap-forum.min.css": 'Content/Themes/superhero/bootstrap-forum.css',
                    "Content/Themes/spacelab/bootstrap-forum.min.css": 'Content/Themes/spacelab/bootstrap-forum.css',
                    "Content/Themes/solar/bootstrap-forum.min.css": 'Content/Themes/solar/bootstrap-forum.css',
                    "Content/Themes/slate/bootstrap-forum.min.css": 'Content/Themes/slate/bootstrap-forum.css',
                    "Content/Themes/sketchy/bootstrap-forum.min.css": 'Content/Themes/sketchy/bootstrap-forum.css',
                    "Content/Themes/simplex/bootstrap-forum.min.css": 'Content/Themes/simplex/bootstrap-forum.css',
                    "Content/Themes/sandstone/bootstrap-forum.min.css": 'Content/Themes/sandstone/bootstrap-forum.css',
                    "Content/Themes/quartz/bootstrap-forum.min.css": 'Content/Themes/quartz/bootstrap-forum.css',
                    "Content/Themes/pulse/bootstrap-forum.min.css": 'Content/Themes/pulse/bootstrap-forum.css',
                    "Content/Themes/morph/bootstrap-forum.min.css": 'Content/Themes/morph/bootstrap-forum.css',
                    "Content/Themes/minty/bootstrap-forum.min.css": 'Content/Themes/minty/bootstrap-forum.css',
                    "Content/Themes/materia/bootstrap-forum.min.css": 'Content/Themes/materia/bootstrap-forum.css',
                    "Content/Themes/lux/bootstrap-forum.min.css": 'Content/Themes/lux/bootstrap-forum.css',
                    "Content/Themes/lumen/bootstrap-forum.min.css": 'Content/Themes/lumen/bootstrap-forum.css',
                    "Content/Themes/litera/bootstrap-forum.min.css": 'Content/Themes/litera/bootstrap-forum.css',
                    "Content/Themes/journal/bootstrap-forum.min.css": 'Content/Themes/journal/bootstrap-forum.css',
                    "Content/Themes/flatly/bootstrap-forum.min.css": 'Content/Themes/flatly/bootstrap-forum.css',
                    "Content/Themes/darkly/bootstrap-forum.min.css": 'Content/Themes/darkly/bootstrap-forum.css',
                    "Content/Themes/cyborg/bootstrap-forum.min.css": 'Content/Themes/cyborg/bootstrap-forum.css',
                    "Content/Themes/cosmo/bootstrap-forum.min.css": 'Content/Themes/cosmo/bootstrap-forum.css',
                    "Content/Themes/cerulean/bootstrap-forum.min.css": 'Content/Themes/cerulean/bootstrap-forum.css'
                }
            }
        },
        file_append: {
            bootstrap: {
                files: [
                    {
                        append:
                            '\n\n.form-check-custom input {\n    @extend .form-check-input;\n}\n\n.form-check-custom label {\n    @extend .form-check-label\n}\n\n.aspNetDisabled input {\n    @extend .form-check-input;\n}\n\n.aspNetDisabled label {\n    @extend .form-check-label\n}\n\n.form-check-inline li {\n    @extend .form-check-inline;\n    margin-right: 2rem;\n}',
                        input: 'Content/bootstrap/bootstrap.scss',
                        output: 'Content/bootstrap/bootstrap.scss'
                    }
                ]
            }
        }
    });

    // PLUGINS
    grunt.loadNpmTasks('@lodder/grunt-postcss');
    grunt.loadNpmTasks('grunt-contrib-copy');
    grunt.loadNpmTasks('grunt-contrib-uglify');
    grunt.loadNpmTasks('grunt-contrib-cssmin');
    grunt.loadNpmTasks('grunt-sass');
    grunt.loadNpmTasks('grunt-shell');
    grunt.loadNpmTasks('grunt-replace');
    grunt.loadNpmTasks('grunt-file-append');
	grunt.loadNpmTasks('grunt-webpack');

    grunt.registerTask('default',
        [
            'uglify', 'sass', 'postcss', 'cssmin'
        ]);

    grunt.registerTask('translateLanguages',
	    [
		    'shell:translateLanguages'
	    ]);

    grunt.registerTask('updateBootstrap',
        [
            'copy:bootstrap', 'file_append:bootstrap'
        ]);

    grunt.registerTask('updateBootswatchThemes',
        [
            'copy:bootswatchThemes'
        ]);

    grunt.registerTask('updateFontAwesome',
	    [
		    'copy:fontAwesome'
	    ]);

    grunt.registerTask('updateFlagIcons',
        [
            'copy:flagIcons', 'replace:flagIcons'
        ]);

    grunt.registerTask('updateSCEditor',
	    [
		    'copy:SCEditor'
	    ]);

    grunt.registerTask('emailTemplates',
        [
            'shell:emailTemplates', 'shell:emailDigestTemplates'
        ]);

    grunt.registerTask('js',
        [
            'uglify'
        ]);

    grunt.registerTask('css',
        [
            'sass', 'postcss', 'cssmin'
        ]);

    grunt.registerTask('updateDnnVersionNumber',
        'Updates the version numbers in the YAF.NET DNN module manifest',
        function () {
            const manifest = '../../yaf_dnn/Installation/YAF.DotNetNuke.Module.dnn';

            if (!grunt.file.exists(manifest)) {
                grunt.log.writeln(`DNN module manifest not found (${manifest}), skipping.`);
                return;
            }

            const pkg = grunt.config('pkg');
            const [major, minor, patch] = pkg.version.split('.');
            const prefix = `${major.padStart(2, '0')}.${minor}${patch}`;

            let content = grunt.file.read(manifest);

            const moduleRegex = /(<package name="YetAnotherForumDotNet" type="Module" version=")(\d+)\.(\d+)\.(\d+)(")/;
            const current = content.match(moduleRegex);

            if (!current) {
                grunt.fail.warn('Module version not found in the DNN module manifest.');
                return;
            }

            const currentPrefix = `${current[2]}.${current[3]}`;
            let build = parseInt(current[4], 10);

            // the build number is increased with every new version
            if (currentPrefix !== prefix) {
                build++;
            }

            const newVersion = `${prefix}.${String(build).padStart(6, '0')}`;

            // version of both modules
            content = content.replace(
                /(<package name="(?:YetAnotherForumDotNet|YAF\.WhatsNew)" type="Module" version=")[\d.]+(")/g,
                `$1${newVersion}$2`);

            // add the new version to the upgradeVersionsList of both modules
            content = content.replace(/(<upgradeVersionsList>)([\s\S]*?)(\s*<\/upgradeVersionsList>)/g,
                (match, start, list, end) => {
                    if (list.split(',').some(v => v.trim() === newVersion)) {
                        return match;
                    }

                    return `${start}${list.replace(/,?\s*$/, '')},${newVersion}${end}`;
                });

            // build number of the bootstrap bundle
            content = content.replace(
                /(<package name="bootstrap-bundle" type="JavaScript_Library" version="\d+\.\d+\.)\d+(")/,
                `$1${100000 + build}$2`);

            grunt.file.write(manifest, content);

            grunt.log.ok(`DNN module version updated to ${newVersion}`);
        });

    grunt.registerTask('updateSampleAppVersionNumber',
        'Updates the version numbers of the YAF.SampleWebApplication',
        function () {
            const fs = require('fs');
            const appPath = '../../../YAF.SampleWebApplication/YAF.SampleWebApplication/';
            const version = grunt.config('pkg').version;

            const files = [
                {
                    path: `${appPath}package.json`,
                    match: /("version":\s*")[\d.]+(")/,
                    replacement: `$1${version}$2`
                },
                {
                    path: `${appPath}Properties/AssemblyInfo.cs`,
                    match: /(Assembly(?:File)?Version\(")[\d.]+(\.\d+"\))/g,
                    replacement: `$1${version}$2`
                }
            ];

            files.forEach(file => {
                if (!fs.existsSync(file.path)) {
                    grunt.log.writeln(`${file.path} not found, skipping.`);
                    return;
                }

                // use fs directly to keep the BOM and line endings of the files
                const content = fs.readFileSync(file.path, 'utf8');
                const updated = content.replace(file.match, file.replacement);

                if (updated !== content) {
                    fs.writeFileSync(file.path, updated, 'utf8');
                    grunt.log.ok(`${file.path} updated to ${version}`);
                }
            });
        });

    grunt.registerTask('updateMojoPortalVersionNumber',
        'Updates the version numbers of the YAF.NET mojoPortal integration',
        function () {
            const fs = require('fs');
            const mojoPath = '../../../YAFNET-mojoPortal/';
            const version = grunt.config('pkg').version;

            const files = [
                {
                    path: `${mojoPath}README.md`,
                    match: /(YAF\.NET \*\*)[\d.]+(\*\*)/,
                    replacement: `$1${version}$2`
                },
                {
                    path: `${mojoPath}yaf_mojoportal/YafForum/YafForumModule.ascx`,
                    match: /(yaf-mojoportal\.css"\) %>\?v=)[\d.]+(")/,
                    replacement: `$1${version}$2`
                }
            ];

            files.forEach(file => {
                if (!fs.existsSync(file.path)) {
                    grunt.log.writeln(`${file.path} not found, skipping.`);
                    return;
                }

                // use fs directly to keep the BOM and line endings of the files
                const content = fs.readFileSync(file.path, 'utf8');
                const updated = content.replace(file.match, file.replacement);

                if (updated !== content) {
                    fs.writeFileSync(file.path, updated, 'utf8');
                    grunt.log.ok(`${file.path} updated to ${version}`);
                }
            });
        });

    grunt.registerTask('updateVersionNumber',
	    [
		    'replace:version', 'updateDnnVersionNumber', 'updateSampleAppVersionNumber',
		    'updateMojoPortalVersionNumber'
	    ]);
};
