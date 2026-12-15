Pod::Spec.new do |s|
  s.name           = 'Recitations'
  s.version        = '1.0.0'
  s.summary        = 'Plays and downloads the recitations, also with the phone locked'
  s.author         = 'Arion'
  s.homepage       = 'https://github.com/arionukshini/Salah-Times'
  s.license        = 'Proprietary'
  s.platforms      = { :ios => '16.4' }
  s.swift_version  = '5.9'
  s.source         = { :git => '' }
  s.static_framework = true

  s.dependency 'ExpoModulesCore'

  s.pod_target_xcconfig = { 'DEFINES_MODULE' => 'YES' }
  s.source_files = '**/*.swift'
end
