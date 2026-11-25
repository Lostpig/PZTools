const fs = require('fs')
const path = require('path')

const filePath = path.join(__dirname, `languages.json`)

const readLanguagesJson = () => {
    const text = fs.readFileSync(filePath, { encoding: 'utf-8' })
    // console.log(text)
    return JSON.parse(text)
}

const createLanguageFiles = (json) => {
    for (let lang of json.languages) {
        createLanguageFile(lang.value, json.fields)
    }
}
const createLanguageFile = (lang, fields) => {
    const p = path.join(__dirname, `${lang}.json`)

    let map = {}
    let oldMap = null
    if (fs.existsSync(p)) {
        const text = fs.readFileSync(p, { encoding: 'utf-8' })
        oldMap = JSON.parse(text)
    }

    for (const f of fields) {
        if (oldMap && oldMap[f]) {
            map[f] = oldMap[f]
        } else {
            map[f] = `[missing]${f}`
        }
    }

    fs.writeFileSync(p, JSON.stringify(map, null, 2), { encoding: 'utf-8' })
    console.log(`Updated ${lang}.json`)
}

const exec = () => {
    const json = readLanguagesJson()
    createLanguageFiles(json)
}

exec()